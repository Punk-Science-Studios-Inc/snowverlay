pragma ComponentBehavior: Bound
import QtQuick
import Quickshell
import Quickshell.Wayland
import "Snow.js" as Snow

Item {
  id: root

  property var shell: null
  property var manifest: null
  property var service: null
  property bool showingSettings: false
  property bool snowing: false
  property bool ending: false
  property int endingScreens: 0
  readonly property bool opened: showingSettings || snowing
  property int density: 2

  function open(payloadJson) {
    if (Snow.wantsSettings(payloadJson)) {
      expiry.stop()
      snowing = false
      showingSettings = true
      return
    }

    const options = Snow.overlayOptions(payloadJson)
    stopEnding()
    showingSettings = false
    density = options.density
    expiry.interval = options.durationSeconds * 1000
    snowing = true
    expiry.restart()
  }

  function close() {
    expiry.stop()
    stopEnding()
    snowing = false
    showingSettings = false
  }

  function dismiss() {
    if (shell && manifest)
      shell.hide(manifest.id)
    else
      close()
  }

  // A snowfall that runs its time winds down on every screen, then the overlay is hidden.
  // Hiding the plugin (stop, settings) stays immediate.
  function end() {
    endingScreens = Quickshell.screens.length
    ending = true
    endLimit.restart()
  }

  function stopEnding() {
    ending = false
    endLimit.stop()
  }

  function screenFinished() {
    if (!ending)
      return
    endingScreens--
    if (endingScreens <= 0)
      dismiss()
  }

  Timer {
    id: expiry
    onTriggered: root.end()
  }

  Timer {
    id: endLimit
    interval: (Snow.simulation.drainMaxSeconds + Snow.simulation.fadeSeconds + 2) * 1000
    onTriggered: root.dismiss()
  }

  Loader {
    active: root.showingSettings
    sourceComponent: SettingsWindow {
      service: root.service
      onDismissed: Qt.callLater(root.dismiss)
    }
  }

  Variants {
    model: root.snowing ? Quickshell.screens : []

    PanelWindow {
      required property var modelData

      screen: modelData
      visible: root.snowing
      anchors { top: true; bottom: true; left: true; right: true }
      color: "transparent"
      mask: Region {}
      exclusionMode: ExclusionMode.Ignore
      WlrLayershell.layer: WlrLayer.Overlay
      WlrLayershell.keyboardFocus: WlrKeyboardFocus.None
      WlrLayershell.namespace: "snowverlay"

      Snowfall {
        anchors.fill: parent
        density: root.density
        ending: root.ending
        onFinished: root.screenFinished()
      }
    }
  }
}
