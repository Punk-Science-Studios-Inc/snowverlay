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
  property bool lockedOnLoad: false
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
    if (preferences.text() === serialized) {
      settingsSaved()
      return
    }

    pendingSettings = next
    pendingText = serialized
    createSettings.running = true
  }

  function failSave() {
    pendingSettings = null
    settingsSaveFailed()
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

  FileView {
    id: preferences

    path: root.settingsPath
    watchChanges: true
    printErrors: false
    atomicWrites: true
    onLoaded: {
      root.settings = Snow.settings(text())
      if (!root.lockedOnLoad) {
        root.lockedOnLoad = true
        lockSettings.running = true
      }
    }
    onLoadFailed: root.settings = null
    onFileChanged: {
      if (!root.pendingSettings)
        reload()
    }
    onSaved: {
      root.settings = root.pendingSettings
      root.pendingSettings = null
      root.settingsSaved()
    }
    onSaveFailed: root.failSave()
  }

  // Create the file before the first write and keep it owner-only (0600).
  // QSaveFile keeps an existing file's permissions on each atomic save.
  Process {
    id: createSettings
    command: ["/usr/bin/touch", root.settingsPath]
    onExited: function(exitCode, exitStatus) {
      if (exitCode === 0 && exitStatus === 0)
        lockSettings.running = true
      else
        root.failSave()
    }
  }

  Process {
    id: lockSettings
    command: ["/usr/bin/chmod", "600", root.settingsPath]
    onExited: function(exitCode, exitStatus) {
      if (!root.pendingSettings)
        return

      if (exitCode === 0 && exitStatus === 0)
        preferences.setText(root.pendingText)
      else
        root.failSave()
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
