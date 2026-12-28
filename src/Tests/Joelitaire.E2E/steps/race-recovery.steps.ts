import { expect, type Page } from '@playwright/test'
import { createBdd } from 'playwright-bdd'
import { drawButton, readBoard, readTableau, test, type DrawCommand, type MatchSnapshot } from './fixtures.js'

const { When, Then } = createBdd(test)

const connection = (page: Page, status: string) =>
  page.getByLabel('Race progress').getByText('Opponent ' + status, { exact: true })

function matchPath(page: Page) {
  const [, mode, id] = /^#\/?(race|ranked)\/([a-f0-9-]{36})(?:\/play)?$/i.exec(new URL(page.url()).hash)!
  return '/api/race/' + (mode === 'race' ? 'rooms' : 'ranked') + '/' + id + '/match'
}

function boardState({ version, stockCount, score, wasteCount, wasteCards, tableau, foundations }: MatchSnapshot['game']) {
  return { version, stockCount, score, wasteCount, wasteCards, tableau, foundations }
}

async function readMatch(page: Page): Promise<MatchSnapshot> {
  const response = await page.request.get(matchPath(page))
  expect(response.ok()).toBe(true)
  return response.json()
}

When('the second player draws and the acknowledgment is lost after the server commits', async ({ page, race }) => {
  const guest = race.guest
  const actions = matchPath(guest) + '/actions'
  const before = await readMatch(guest)
  await guest.route(url => url.pathname === actions, async route => {
    const command = route.request().postDataJSON() as DrawCommand
    const response = await route.fetch()
    const committed = await response.json() as MatchSnapshot
    race.lostDraw = { command, status: response.status(), committed }
    await route.abort('connectionreset')
  }, { times: 1 })

  await drawButton(guest).click()
  await expect(guest.getByRole('button', { name: 'Retry move' })).toBeVisible()
  expect(race.lostDraw).toBeDefined()
  const { command, status, committed } = race.lostDraw!
  expect(status).toBe(200)
  expect(command).toEqual({ action: 'draw', commandId: expect.stringMatching(/^[a-f0-9-]{36}$/i), expectedVersion: before.game.version })
  expect(committed.game).toMatchObject({ version: before.game.version + 1, stockCount: 22, score: before.game.score })
  expect(boardState((await readMatch(guest)).game)).toEqual(boardState(committed.game))
  expect((await readMatch(page)).game.stockCount).toBe(23)
})

When('the second player retries the move', async ({ race }) => {
  const guest = race.guest
  const actions = matchPath(guest) + '/actions'
  const [response] = await Promise.all([
    guest.waitForResponse(response => new URL(response.url()).pathname === actions && response.request().method() === 'POST'),
    guest.getByRole('button', { name: 'Retry move' }).click(),
  ])
  expect(response.request().postDataJSON()).toEqual(race.lostDraw!.command)
  expect(response.status()).toBe(200)
  expect((await response.json() as MatchSnapshot).game).toEqual(race.lostDraw!.committed.game)
})

Then('the same command is acknowledged without drawing another card', async ({ race }) => {
  const guest = race.guest
  await expect(guest.getByRole('button', { name: 'Retry move' })).toBeHidden()
  await expect(drawButton(guest)).toHaveAccessibleDescription('22 in stock')
  expect(boardState((await readMatch(guest)).game)).toEqual(boardState(race.lostDraw!.committed.game))
  race.savedBoard = await readBoard(guest)
  race.tableau = await readTableau(guest)
})

When('the second player disconnects and the first player draws again', async ({ page, race }) => {
  race.resumeUrl = race.guest.url()
  await race.guest.close()
  await drawButton(page).click()
  await expect(drawButton(page)).toHaveAccessibleDescription('22 in stock')
})

Then('the first player sees the second player reconnecting', async ({ page }) => {
  await expect(connection(page, 'reconnecting')).toBeVisible({ timeout: 25_000 })
})

When('the second player returns during the grace period', async ({ race }) => {
  race.guest = await race.guest.context().newPage()
  await race.guest.goto(race.resumeUrl)
})

Then('the second player resumes the saved board and original countdown', async ({ page, race }) => {
  await expect(drawButton(race.guest)).toBeEnabled()
  await expect(connection(page, 'playing')).toBeVisible()
  const restored = await readMatch(race.guest)
  const committed = race.lostDraw!.committed
  expect(committed.deadline).toBeTruthy()
  expect(restored).toMatchObject({
    startsAt: committed.startsAt, deadline: committed.deadline, game: boardState(committed.game), playerStatus: 'playing',
  })
  expect(await readBoard(race.guest)).toEqual(race.savedBoard)
  expect(await readTableau(race.guest)).toEqual(race.tableau)
  await expect(drawButton(page)).toHaveAccessibleDescription('22 in stock')
})

When('the second player disconnects again and the grace period expires', async ({ page, race }) => {
  await race.guest.close()
  await expect(connection(page, 'reconnecting')).toBeVisible({ timeout: 25_000 })
  await expect(connection(page, 'conceded')).toBeVisible({ timeout: 70_000 })
  race.guest = await race.guest.context().newPage()
  await race.guest.goto(race.resumeUrl)
})

Then('the returning player has conceded and the first player can still draw', async ({ page, race }) => {
  await expect(race.guest.getByText('You conceded', { exact: true })).toBeVisible()
  await expect(drawButton(race.guest)).toBeDisabled()
  await expect(race.guest.getByRole('button', { name: 'Undo', exact: true })).toBeDisabled()
  const committed = race.lostDraw!.committed
  const ended = await readMatch(race.guest)
  expect(ended).toMatchObject({
    startsAt: committed.startsAt,
    deadline: committed.deadline,
    game: { ...boardState(committed.game), version: committed.game.version + 1 },
    playerStatus: 'conceded',
  })
  expect(Date.parse(ended.playerEndedAt!)).toBeLessThan(Date.parse(ended.deadline))
  await drawButton(page).click()
  await expect(drawButton(page)).toHaveAccessibleDescription('21 in stock')
  expect(await readBoard(race.guest)).toEqual(race.savedBoard)
})

When('the first player concedes with the same score', async ({ page, race }) => {
  for (const player of [page, race.guest]) {
    await expect(player.getByText('Your score 0', { exact: true })).toBeVisible()
  }
  await page.getByRole('button', { name: 'Concede', exact: true }).click()
  await page.getByRole('button', { name: 'Confirm concession' }).click()
  await expect(page.getByText('You conceded', { exact: true })).toBeVisible()
})

