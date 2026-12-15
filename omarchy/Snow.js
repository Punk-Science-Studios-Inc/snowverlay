.pragma library

// Values and behaviour must match spec/snowverlay.json and windows/src/Snowverlay.Core.
const coldBelowCelsius = 5
const defaultProbability = 50
const defaultFrequencyMinutes = 60
const maximumFrequencyMinutes = 1440
const settingsMaxLength = 4096
const weatherTimeoutSeconds = 10
const weatherMaxBytes = 8192
const preview = { durationSeconds: 30, density: 2 }
const snowfallRange = { minimumMinutes: 2, maximumMinutes: 10, densities: 3 }
const simulation = {
  maxFlakes: 360,
  flakeWidthDivisor: 14,
  spawnSeconds: 9,
  maxFrameSeconds: 0.05,
  pileMaxPixels: 5,
  meltSeconds: 30,
  drainMaxSeconds: 15,
  fadeSeconds: 3
}

// Shell scripts for the settings file, run as /usr/bin/sh -c SCRIPT snowverlay PATH ARG.
// Neither follows links: the file must be a regular file owned by the user, or absent.
// Read: ARG is settingsMaxLength. Prints the file without reading past ARG + 1 bytes.
// Exit 3 = absent; 4 = unsafe, too large or unreadable; 10 = read, but not owner-only (0600).
const readSettingsScript = [
  'p=$1 max=$2',
  'if [ ! -e "$p" ] && [ ! -L "$p" ]; then exit 3; fi',
  'if [ -L "$p" ] || [ ! -f "$p" ] || [ ! -O "$p" ]; then exit 4; fi',
  'info=$(/usr/bin/stat -c "%s %a" -- "$p") || exit 4',
  '[ "${info% *}" -le "$max" ] || exit 4',
  '/usr/bin/dd if="$p" iflag=nofollow,nonblock bs=$((max + 1)) count=1 status=none || exit 4',
  '[ "${info#* }" = 600 ] || exit 10'
].join("\n")
// Save: ARG is the new contents. Writes a new owner-only file beside PATH, then renames it
// over PATH, so no existing file's permissions are changed. Exit 4 = unsafe; 1 = failed.
const saveSettingsScript = [
  'p=$1',
  'if [ -e "$p" ] || [ -L "$p" ]; then',
  '  if [ -L "$p" ] || [ ! -f "$p" ] || [ ! -O "$p" ]; then exit 4; fi',
  'fi',
  'umask 077',
  't=$(/usr/bin/mktemp -- "$p.XXXXXX") || exit 1',
  'if printf "%s" "$2" > "$t" && /usr/bin/sync -- "$t" && /usr/bin/mv -fT -- "$t" "$p"; then exit 0; fi',
  '/usr/bin/rm -f -- "$t"',
  'exit 1'
].join("\n")

function settings(text) {
  if (text.length > settingsMaxLength)
    return null

  try {
    const value = JSON.parse(text)
    if (!value || typeof value !== "object" || Array.isArray(value))
      return null

    const probability = value.probability === undefined ? defaultProbability : value.probability
    if (!Number.isInteger(probability) || probability < 0 || probability > 100)
      return null

    const snowAnyway = value.snowAnyway === undefined ? false : value.snowAnyway
    if (typeof snowAnyway !== "boolean")
      return null

    const frequencyMinutes = value.frequencyMinutes === undefined
      ? defaultFrequencyMinutes : value.frequencyMinutes
    if (!Number.isInteger(frequencyMinutes) || frequencyMinutes < 1
        || frequencyMinutes > maximumFrequencyMinutes)
      return null

    const latitude = coordinate(value.latitude, 90)
    const longitude = coordinate(value.longitude, 180)
    if (latitude === undefined || longitude === undefined)
      return null

    return {
      latitude: latitude,
      longitude: longitude,
      probability: probability,
      snowAnyway: snowAnyway,
      frequencyMinutes: frequencyMinutes
    }
  } catch (error) {
    return null
  }
}

// Returns null for a missing coordinate and undefined for an invalid one.
function coordinate(value, max) {
  if (value === undefined || value === null)
    return null
  return Number.isFinite(value) && Math.abs(value) <= max ? value : undefined
}

function weatherUrl(settings) {
  if (!settings || settings.snowAnyway || settings.probability === 0
      || settings.latitude === null || settings.longitude === null)
    return ""

  return "https://api.open-meteo.com/v1/forecast?latitude=" + settings.latitude.toFixed(2)
    + "&longitude=" + settings.longitude.toFixed(2)
    + "&current=temperature_2m&temperature_unit=celsius"
}

function temperature(output) {
  if (output.length > weatherMaxBytes + 4 || !output.endsWith("\n200"))
    return NaN

  try {
    const weather = JSON.parse(output.slice(0, -4))
    const degrees = weather.current.temperature_2m
    return weather.current_units.temperature_2m === "°C" && Number.isFinite(degrees)
      ? degrees : NaN
  } catch (error) {
    return NaN
  }
}

function isCold(degrees) {
  return Number.isFinite(degrees) && degrees < coldBelowCelsius
}

function snowfall(probability, random) {
  if (random() * 100 >= probability)
    return null

  const minutes = snowfallRange.minimumMinutes + Math.floor(random()
    * (snowfallRange.maximumMinutes - snowfallRange.minimumMinutes + 1))
  return {
    durationSeconds: minutes * 60,
    density: 1 + Math.floor(random() * snowfallRange.densities)
  }
}

function wantsSettings(payload) {
  if (typeof payload !== "string" || payload.length > 128)
    return false

  try {
    return JSON.parse(payload)?.settings === true
  } catch (error) {
    return false
  }
}

function overlayOptions(payload) {
  if (typeof payload !== "string" || payload.length > 128)
    return preview

  try {
    const value = JSON.parse(payload)
    if (value
        && Number.isInteger(value.durationSeconds)
        && value.durationSeconds >= preview.durationSeconds
        && value.durationSeconds <= snowfallRange.maximumMinutes * 60
        && Number.isInteger(value.density) && value.density >= 1 && value.density <= snowfallRange.densities)
      return value
  } catch (error) {
    return preview
  }
  return preview
}
