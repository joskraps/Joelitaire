import { legacyGameDestination } from './legacyGameDestination'

const destination = legacyGameDestination(window.location)
if (destination) window.location.replace(destination)
