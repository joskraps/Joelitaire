const fs = require('node:fs/promises')
const path = require('node:path')
const { chromium } = require('../src/Tests/Joelitaire.E2E/node_modules/@playwright/test')

const suits = ['clubs', 'diamonds', 'hearts', 'spades']
const ranks = ['jack', 'queen', 'king', 'ace']
const cells = ranks.flatMap(rank => suits.map(suit => `${rank}-${suit}`))
const opening = ['ace-spades', 'queen-diamonds', 'king-spades', 'jack-spades']

async function readCell(source, deck, cell) {
  try {
    return await fs.readFile(path.join(source, `${deck}-${cell}.png`))
  } catch (error) {
    if (error.code === 'ENOENT' && cell.startsWith('ace-')) return null
    throw error
  }
}

async function pack() {
  const [sourceArgument, outputArgument] = process.argv.slice(2)
  if (!sourceArgument || !outputArgument) throw new Error('Usage: node scripts/pack-deck-artwork.cjs <source-directory> <output-directory>')
  const source = path.resolve(sourceArgument)
  const output = path.resolve(outputArgument)
  const backs = (await fs.readdir(source)).filter(file => file.endsWith('-back.png')).sort()
  if (!backs.length) throw new Error('No deck backs found in the source directory.')
  await fs.mkdir(output, { recursive: true })

  const browser = await chromium.launch()
  try {
    const page = await browser.newPage()
    const comparison = []
    for (const back of backs) {
      const deck = back.slice(0, -'-back.png'.length)
      const backBytes = (await fs.stat(path.join(source, back))).size
      const originals = await Promise.all(cells.map(cell => readCell(source, deck, cell)))
      const encoded = await page.evaluate(async images => {
        const width = 225
        const height = 300
        const canvas = document.createElement('canvas')
        canvas.width = 4 * width
        canvas.height = 4 * height
        const context = canvas.getContext('2d')
        for (const [index, base64] of images.entries()) {
          if (!base64) continue
          const image = new Image()
          image.src = 'data:image/png;base64,' + base64
          await image.decode()
          const scale = Math.min(width / image.width, height / image.height)
          const scaledWidth = image.width * scale
          const scaledHeight = image.height * scale
          const x = index % 4 * width + (width - scaledWidth) / 2
          const y = Math.floor(index / 4) * height + (height - scaledHeight) / 2
          context.drawImage(image, x, y, scaledWidth, scaledHeight)
        }
        const result = canvas.toDataURL('image/webp', 0.92)
        if (!result.startsWith('data:image/webp;base64,')) throw new Error('WebP encoding is unavailable.')
        return result.split(',')[1]
      }, originals.map(file => file?.toString('base64') ?? null))

      const sprite = Buffer.from(encoded, 'base64')
      await fs.writeFile(path.join(output, `${deck}-faces.webp`), sprite)
      if (source !== output) await fs.copyFile(path.join(source, back), path.join(output, back))
      const openingFaces = opening.map(cell => originals[cells.indexOf(cell)]).filter(Boolean)
      comparison.push({
        deck,
        backBytes,
        openingOldRequests: 1 + openingFaces.length,
        openingOldBytes: backBytes + openingFaces.reduce((bytes, file) => bytes + file.length, 0),
        fullOldRequests: 1 + originals.filter(Boolean).length,
        fullOldBytes: backBytes + originals.reduce((bytes, file) => bytes + (file?.length ?? 0), 0),
        spriteRequests: 2,
        spriteBytes: backBytes + sprite.length,
      })
    }
    console.log(JSON.stringify(comparison, null, 2))
  } finally {
    await browser.close()
  }
}

pack().catch(error => {
  console.error(error.message)
  process.exitCode = 1
})
