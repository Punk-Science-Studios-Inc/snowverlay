import QtQuick
import Quickshell
import Quickshell.Io
import "Snow.js" as Snow

Item {
  id: root

  property var shell: null
  property var manifest: null

  property var settings: null
  property var pendingSettings: null
  property string pendingText: ""
  property bool notifySave: false
  property string savedText: ""
  property string requestedUrl: ""
  readonly property bool ready: shell !== null && manifest !== null
  readonly property bool localMode: ready && !!settings && settings.snowAnyway && settings.probability > 0
  readonly property string weatherUrl: ready ? Snow.weatherUrl(settings) : ""
  readonly property int frequencyInterval: (settings?.frequencyMinutes ?? Snow.defaultFrequencyMinutes) * 60 * 1000
  readonly property string configHome: Quickshell.env("XDG_CONFIG_HOME")
    || Quickshell.env("HOME") + "/.config"
  property string settingsPath: configHome + "/snowverlay.json"

  signal settingsSaved
  signal settingsSaveFailed

  function saveSettings(candidate) {
    if (pendingSettings)
      return

    const next = Snow.settings(JSON.stringify(candidate))
    if (!next) {
      settingsSaveFailed()
      return
    }

    const serialized = JSON.stringify(next, null, 2) + "\n"
    if (savedText === serialized) {
      settingsSaved()
      return
    }

    writeSettings(next, serialized, true)
  }

  function writeSettings(next, serialized, notify) {
    pendingSettings = next
    pendingText = serialized
    notifySave = notify
    saveFile.running = true
  }

  function checkWeather() {
    if (!weatherUrl || weather.running)
      return

    requestedUrl = weatherUrl
    weather.running = true
  }

  function rollForSnow() {
    if (!ready || !settings || shell.isPluginOpen(manifest.id))
      return

    const event = Snow.snowfall(settings.probability, Math.random)
    if (event)
      shell.summon(manifest.id, JSON.stringify(event))
  }

  onWeatherUrlChanged: {
    if (weatherUrl) {
      weatherSchedule.restart()
    } else {
      weatherSchedule.stop()
      weather.running = false
    }
  }

  // Reads and saves the settings file through Snow.js scripts that never follow links,
  // never read more than settingsMaxLength + 1 bytes and only write new owner-only (0600) files.
  Process {
    id: loadFile
    running: true
    command: ["/usr/bin/sh", "-c", Snow.readSettingsScript, "snowverlay",
      root.settingsPath, String(Snow.settingsMaxLength)]
    stdout: StdioCollector { id: loaded }

    onExited: function(exitCode, exitStatus) {
      const read = exitStatus === 0 && (exitCode === 0 || exitCode === 10)
      root.settings = read ? Snow.settings(loaded.text) : null
      root.savedText = root.settings ? loaded.text : ""
      // Rewrites a valid file that is not owner-only as a new 0600 file.
      if (exitCode === 10 && root.settings && !root.pendingSettings)
        root.writeSettings(root.settings, JSON.stringify(root.settings, null, 2) + "\n", false)
    }
  }

  Process {
    id: saveFile
    command: ["/usr/bin/sh", "-c", Snow.saveSettingsScript, "snowverlay",
      root.settingsPath, root.pendingText]

    onExited: function(exitCode, exitStatus) {
      const saved = exitCode === 0 && exitStatus === 0
      if (saved) {
        root.settings = root.pendingSettings
        root.savedText = root.pendingText
      }
      root.pendingSettings = null
      if (root.notifySave) {
        if (saved)
          root.settingsSaved()
        else
          root.settingsSaveFailed()
      }
    }
  }

  Timer {
    id: weatherSchedule
    interval: root.frequencyInterval
    repeat: true
    triggeredOnStart: true
    onTriggered: root.checkWeather()
  }

  Timer {
    interval: root.frequencyInterval
    running: root.localMode
    repeat: true
    onTriggered: root.rollForSnow()
  }

  Process {
    id: weather
    command: [
      "/usr/bin/curl", "--disable", "--silent", "--fail", "--proto", "=https",
      "--connect-timeout", "5", "--max-time", String(Snow.weatherTimeoutSeconds),
      "--max-filesize", String(Snow.weatherMaxBytes),
      "--write-out", "\n%{http_code}", "--url", root.requestedUrl
    ]
    stdout: StdioCollector { id: response }

    onExited: function(exitCode, exitStatus) {
      if (root.requestedUrl !== root.weatherUrl) {
        Qt.callLater(root.checkWeather)
        return
      }

      if (exitCode === 0 && exitStatus === 0 && root.weatherUrl
          && Snow.isCold(Snow.temperature(response.text)))
        root.rollForSnow()
    }
  }
}
