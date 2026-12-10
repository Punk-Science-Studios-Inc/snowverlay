import QtQuick
import QtQuick.Controls.Fusion
import QtQuick.Layouts
import qs.Commons as Commons
import "Snow.js" as Snow

Window {
  id: window

  required property var service
  signal dismissed

  property bool saveFailed: false
  readonly property bool saving: !!service && !!service.pendingSettings

  title: strings.t("settings.title")
  transientParent: null
  visible: true
  width: Math.max(420, form.implicitWidth + 48)
  height: form.implicitHeight + 48
  minimumWidth: 360
  minimumHeight: form.implicitHeight + 48
  color: Commons.Color.background
  palette.window: Commons.Color.background
  palette.windowText: Commons.Color.foreground
  palette.base: Commons.Color.background
  palette.text: Commons.Color.foreground
  palette.button: Qt.lighter(Commons.Color.background, 1.24)
  palette.buttonText: Commons.Color.foreground
  palette.highlight: Commons.Color.accent
  palette.highlightedText: Commons.Color.background

  onClosing: dismissed()

  function readCoordinate(field) {
    return field.text.trim() === "" ? null : Number(field.text)
  }

  Component.onCompleted: {
    const current = service ? service.settings : null
    if (current) {
      anyway.checked = current.snowAnyway
      probability.value = current.probability
      frequency.value = current.frequencyMinutes
      latitude.text = current.latitude === null ? "" : String(current.latitude)
      longitude.text = current.longitude === null ? "" : String(current.longitude)
    }
  }

  Connections {
    target: window.service
    function onSettingsSaved() { window.dismissed() }
    function onSettingsSaveFailed() { window.saveFailed = true }
  }

  Commons.Translations {
    id: strings
    directory: Qt.resolvedUrl("i18n")
  }

  ColumnLayout {
    id: form

    anchors.fill: parent
    anchors.margins: 24
    spacing: 12
    focus: true
    Keys.onEscapePressed: window.dismissed()

    CheckBox {
      id: anyway
      text: strings.t("settings.snowAnyway")
    }

    Label {
      Layout.fillWidth: true
      text: strings.t(anyway.checked ? "settings.localHelp" : "settings.weatherHelp")
      textFormat: Text.PlainText
      wrapMode: Text.WordWrap
    }

    GridLayout {
      Layout.fillWidth: true
      columns: 2
      enabled: !anyway.checked

      Label {
        id: latitudeLabel
        text: strings.t("settings.latitude")
        textFormat: Text.PlainText
      }

      TextField {
        id: latitude
        Layout.fillWidth: true
        Accessible.name: latitudeLabel.text
        maximumLength: 16
        validator: DoubleValidator {
          bottom: -90
          top: 90
          notation: DoubleValidator.StandardNotation
          locale: "C"
        }
      }

      Label {
        id: longitudeLabel
        text: strings.t("settings.longitude")
        textFormat: Text.PlainText
      }

      TextField {
        id: longitude
        Layout.fillWidth: true
        Accessible.name: longitudeLabel.text
        maximumLength: 16
        validator: DoubleValidator {
          bottom: -180
          top: 180
          notation: DoubleValidator.StandardNotation
          locale: "C"
        }
      }
    }

    GridLayout {
      Layout.fillWidth: true
      columns: 2

      Label {
        id: chanceLabel
        text: strings.t("settings.probability")
        textFormat: Text.PlainText
      }

      SpinBox {
        id: probability
        Accessible.name: chanceLabel.text
        from: 0
        to: 100
        value: 50
        editable: true
      }

      Label {
        id: frequencyLabel
        text: strings.t("settings.frequency")
        textFormat: Text.PlainText
      }

      SpinBox {
        id: frequency
        Accessible.name: frequencyLabel.text
        from: 1
        to: Snow.maximumFrequencyMinutes
        value: Snow.defaultFrequencyMinutes
        editable: true
      }
    }

    Label {
      visible: window.saveFailed
      Layout.fillWidth: true
      text: strings.t("settings.saveFailed")
      textFormat: Text.PlainText
      wrapMode: Text.WordWrap
    }

    RowLayout {
      Layout.fillWidth: true
      Layout.alignment: Qt.AlignRight

      Button {
        text: strings.t("settings.cancel")
        onClicked: window.dismissed()
      }

      Button {
        text: strings.t("settings.save")
        enabled: !!window.service && !window.saving && (anyway.checked
          || ((latitude.text.trim() === "" || latitude.acceptableInput)
              && (longitude.text.trim() === "" || longitude.acceptableInput)))

        onClicked: {
          window.saveFailed = false
          window.service.saveSettings({
            snowAnyway: anyway.checked,
            probability: probability.value,
            frequencyMinutes: frequency.value,
            latitude: window.readCoordinate(latitude),
            longitude: window.readCoordinate(longitude)
          })
        }
      }
    }
  }
}
