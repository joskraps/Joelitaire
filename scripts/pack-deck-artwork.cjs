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
        const padding = 10
        const canvas = document.createElement('canvas')
        canvas.width = 4 * width
        canvas.height = 4 * height
        const context = canvas.getContext('2d')
        function trimFace(image) {
          const matte = document.createElement('canvas')
          const w = matte.width = image.width
          const h = matte.height = image.height
          const paint = matte.getContext('2d', { willReadFrequently: true })
          paint.drawImage(image, 0, 0)
          const pixels = paint.getImageData(0, 0, w, h)
          const data = pixels.data
          const corners = [0, w - 1, w * (h - 1), w * h - 1].map(index => Array.from(data.slice(index * 4, index * 4 + 4)))
          // Only clear matte-colored pixels reachable from the outside of the portrait.
          if (corners.every(color => color[3] === 255)) {
            const brightness = ([r, g, b]) => (r + g + b) / 3
            const darkMatte = corners.filter(color => brightness(color) < 90).length >= 3
            const samples = [...corners]
            for (let n = 1; n <= 8; n++) {
              const x = Math.round(n * (w - 1) / 9)
              const y = Math.round(n * (h - 1) / 9)
              for (const index of [x, w * (h - 1) + x, y * w, y * w + w - 1])
                samples.push(Array.from(data.slice(index * 4, index * 4 + 3)))
            }
            const matteColors = samples.filter(color => (darkMatte ? brightness(color) < 90 : brightness(color) > 153) &&
              samples.filter(other =>
                Math.max(...color.slice(0, 3).map((value, channel) => Math.abs(value - other[channel]))) <= 24).length >= 3)
            const visited = new Uint8Array(w * h)
            const queue = []
            function visit(x, y) {
              if (x < 0 || x >= w || y < 0 || y >= h) return
              const index = y * w + x
              if (visited[index]) return
              visited[index] = 1
              const p = index * 4
              const matches = matteColors.some(([r, g, b]) =>
                Math.max(Math.abs(data[p] - r), Math.abs(data[p + 1] - g), Math.abs(data[p + 2] - b)) <= 24)
              if (!matches) return
              data[p + 3] = 0
              queue.push(index)
            }
            for (let x = 0; x < w; x++) {
              visit(x, 0)
              visit(x, h - 1)
            }
            for (let y = 0; y < h; y++) {
              visit(0, y)
              visit(w - 1, y)
            }
            for (let i = 0; i < queue.length; i++) {
              const x = queue[i] % w
              const y = Math.floor(queue[i] / w)
              visit(x + 1, y)
              visit(x - 1, y)
              visit(x, y + 1)
              visit(x, y - 1)
            }
            paint.putImageData(pixels, 0, 0)
          }
          let left = w
          let top = h
          let right = -1
          let bottom = -1
          for (let y = 0; y < h; y++) {
            for (let x = 0; x < w; x++) {
              if (data[(y * w + x) * 4 + 3] === 0) continue
              left = Math.min(left, x)
              right = Math.max(right, x)
              top = Math.min(top, y)
              bottom = Math.max(bottom, y)
            }
          }
          if (right < left) throw new Error('An illustration is blank after backdrop removal.')
          return { matte, left, top, width: right - left + 1, height: bottom - top + 1 }
        }
        for (const [index, base64] of images.entries()) {
          if (!base64) continue
          const image = new Image()
          image.src = 'data:image/png;base64,' + base64
          await image.decode()
          const face = trimFace(image)
          const scale = Math.min((width - 2 * padding) / face.width, (height - 2 * padding) / face.height)
          const scaledWidth = face.width * scale
          const scaledHeight = face.height * scale
          const x = index % 4 * width + (width - scaledWidth) / 2
          const y = Math.floor(index / 4) * height + (height - scaledHeight) / 2
          context.drawImage(face.matte, face.left, face.top, face.width, face.height, x, y, scaledWidth, scaledHeight)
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
