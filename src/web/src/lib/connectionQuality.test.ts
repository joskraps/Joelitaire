import { expect, test } from 'vitest'
import { connectionQuality } from './connectionQuality'

test.each([
  [150, 'Good'],
  [151, 'Fair'],
  [300, 'Fair'],
  [301, 'Slow'],
])('classifies %i ms as %s', (milliseconds, expected) => {
  expect(connectionQuality(milliseconds)).toBe(expected)
})
