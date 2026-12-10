pragma ComponentBehavior: Bound
import QtQuick
import QtQuick.Controls.Basic
import QtQuick.Layouts
import qs.Commons as Commons
import "Snow.js" as Snow
import "Brand.js" as Brand

// Layout and copy mirror windows/src/Snowverlay/SettingsWindow.xaml; strings come from i18n/en.json.
Window {
  id: window

  required property var service
  signal dismissed

  property bool saveFailed: false
  readonly property bool saving: !!service && !!service.pendingSettings
  readonly property string ui: mono.font.family
  readonly property bool valid: (anyway.checked || (coordinateOk(latitude) && coordinateOk(longitude)))
    && chance.acceptableInput && frequency.acceptableInput

  title: strings.t("settings.title")
  transientParent: null
  visible: true
  width: 580
  height: content.implicitHeight + 34
  minimumWidth: 580
  maximumWidth: 580
  minimumHeight: content.implicitHeight + 34
  maximumHeight: content.implicitHeight + 34
  color: Brand.paper

  onClosing: dismissed()

  function coordinateOk(field) {
    return field.text.trim() === "" || field.acceptableInput
  }

  function readCoordinate(field) {
    return field.text.trim() === "" ? null : Number(field.text)
  }

  Component.onCompleted: {
    const current = service ? service.settings : null
    anyway.checked = current ? current.snowAnyway : false
    chance.text = String(current ? current.probability : Snow.defaultProbability)
    frequency.text = String(current ? current.frequencyMinutes : Snow.defaultFrequencyMinutes)
    latitude.text = current && current.latitude !== null ? String(current.latitude) : ""
    longitude.text = current && current.longitude !== null ? String(current.longitude) : ""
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

  FontLoader { id: mono; source: "assets/fonts/JetBrainsMono-Regular.ttf" }
  FontLoader { source: "assets/fonts/JetBrainsMono-Bold.ttf" }
  FontLoader { id: display; source: "assets/fonts/BricolageGrotesque-ExtraBold.ttf" }

  component Body: Text {
    Layout.fillWidth: true
    color: Brand.muted
    font.family: window.ui
    font.pixelSize: 13
    textFormat: Text.PlainText
    wrapMode: Text.WordWrap
  }

  component Entry: TextField {
    Layout.fillWidth: true
    color: Brand.ink
    font.family: window.ui
    font.pixelSize: 13
    padding: 8
    selectByMouse: true
    selectionColor: Brand.ink
    selectedTextColor: Brand.paper
    background: Rectangle {
      color: Brand.field
      radius: 4
      border.width: 1.5
      border.color: parent.activeFocus ? Brand.ink : Brand.fieldBorder
    }
  }

  component Caption: Text {
    color: Brand.ink
    font.family: window.ui
    font.pixelSize: 12
    font.bold: true
    textFormat: Text.PlainText
    Layout.bottomMargin: 6
  }

  component BrandButton: Button {
    id: control
    property bool primary: false
    font.family: window.ui
    font.pixelSize: 12
    font.bold: true
    leftPadding: 20
    rightPadding: 20
    topPadding: 10
    bottomPadding: 10
    implicitWidth: Math.max(100, implicitContentWidth + leftPadding + rightPadding)
    opacity: enabled ? 1 : 0.5
    contentItem: Text {
      text: control.text
      font: control.font
      color: control.primary ? Brand.paper : Brand.ink
      horizontalAlignment: Text.AlignHCenter
      verticalAlignment: Text.AlignVCenter
    }
    background: Rectangle {
      radius: 4
      border.width: 1.5
      border.color: Brand.ink
      color: control.primary ? (control.hovered ? Brand.inkHover : Brand.ink)
        : (control.hovered ? Brand.paperHover : "transparent")
    }
  }

  ColumnLayout {
    id: content

    x: 24
    y: 20
    width: 532
    spacing: 0
    focus: true
    Keys.onEscapePressed: window.dismissed()

    Rectangle {
      Layout.fillWidth: true
      Layout.preferredHeight: 164
      radius: 4
      color: Brand.ink
      clip: true

      Repeater {
        model: {
          const flakes = []
          let seed = 7
          const next = () => (seed = (seed * 16807) % 2147483647) / 2147483647
          for (let i = 0; i < 70; i++) {
            const flake = { size: 2 + next() * 3.5, opacity: 0.2 + next() * 0.6, x: next() * 532, y: next() * 150 }
            if (!(flake.x < 340 && flake.y > 12 && flake.y < 150))
              flakes.push(flake)
          }
          return flakes
        }
        delegate: Rectangle {
          required property var modelData
          x: modelData.x
          y: modelData.y
          width: modelData.size
          height: modelData.size
          radius: width / 2
          color: Brand.paper
          opacity: modelData.opacity
        }
      }

      Canvas {
        anchors { left: parent.left; right: parent.right; bottom: parent.bottom; bottomMargin: -1 }
        height: 16
        onPaint: {
          const context = getContext("2d")
          context.reset()
          context.fillStyle = Brand.paper
          context.beginPath()
          context.moveTo(0, height)
          context.lineTo(0, height * 10 / 16)
          context.bezierCurveTo(width * 0.24, height * 2 / 16, width * 0.62, 0, width, height * 9 / 16)
          context.lineTo(width, height)
          context.closePath()
          context.fill()
        }
      }

      ColumnLayout {
        x: 28
        y: 20
        spacing: 0

        Row {
          spacing: 0
          Accessible.name: "punk.science"
          Repeater {
            model: [1, 0.6, 0.3]
            delegate: Rectangle {
              required property real modelData
              required property int index
              anchors.verticalCenter: parent.verticalCenter
              width: 8 + (index === 2 ? 7 : 3)
              height: 8
              color: "transparent"
              Rectangle { width: 8; height: 8; radius: 4; color: Brand.glacier; opacity: parent.modelData }
            }
          }
          Text {
            text: "punk.science"
            color: Brand.paper
            font.family: window.ui
            font.pixelSize: 16
            font.bold: true
          }
        }

        Text {
          Layout.topMargin: 12
          text: strings.t("settings.presents")
          color: Brand.screenMuted
          font.family: window.ui
          font.pixelSize: 10
        }

        Text {
          Layout.leftMargin: -2
          text: "Snowverlay"
          color: Brand.paper
          font.family: display.font.family
          font.weight: Font.ExtraBold
          font.pixelSize: 40
        }

        Text {
          text: strings.t("settings.tagline") + " <font color=\"" + Brand.glacier + "\">✓</font>"
          textFormat: Text.StyledText
          color: Brand.screenMuted
          font.family: window.ui
          font.pixelSize: 12
        }
      }
    }

    Body { Layout.topMargin: 16; text: strings.t("settings.intro") }

    CheckBox {
      id: anyway
      Layout.topMargin: 14
      text: strings.t("settings.snowAnyway")
      font.family: window.ui
      font.pixelSize: 13
      spacing: 10
      padding: 0
      indicator: Rectangle {
        x: anyway.leftPadding
        anchors.verticalCenter: parent.verticalCenter
        width: 20
        height: 20
        radius: 4
        border.width: 1.5
        border.color: Brand.ink
        color: anyway.checked ? Brand.ink : (anyway.hovered ? Brand.paperHover : Brand.field)
        Canvas {
          anchors.fill: parent
          visible: anyway.checked
          onPaint: {
            const context = getContext("2d")
            context.reset()
            context.strokeStyle = Brand.glacier
            context.lineWidth = 2.4
            context.beginPath()
            context.moveTo(5, 10)
            context.lineTo(8.5, 13.5)
            context.lineTo(15, 6)
            context.stroke()
          }
        }
      }
      contentItem: Text {
        text: anyway.text
        font: anyway.font
        color: Brand.ink
        leftPadding: anyway.indicator.width + anyway.spacing
        verticalAlignment: Text.AlignVCenter
      }
    }

    Body {
      Layout.topMargin: 10
      text: strings.t(anyway.checked ? "settings.localHelp" : "settings.weatherHelp")
    }

    RowLayout {
      Layout.topMargin: 12
      Layout.fillWidth: true
      spacing: 16
      enabled: !anyway.checked
      opacity: enabled ? 1 : 0.45

      ColumnLayout {
        Layout.fillWidth: true
        Layout.preferredWidth: 1
        spacing: 0
        Caption { id: latitudeLabel; text: strings.t("settings.latitude") }
        Entry {
          id: latitude
          Accessible.name: latitudeLabel.text
          maximumLength: 16
          validator: DoubleValidator { bottom: -90; top: 90; notation: DoubleValidator.StandardNotation; locale: "C" }
        }
      }

      ColumnLayout {
        Layout.fillWidth: true
        Layout.preferredWidth: 1
        spacing: 0
        Caption { id: longitudeLabel; text: strings.t("settings.longitude") }
        Entry {
          id: longitude
          Accessible.name: longitudeLabel.text
          maximumLength: 16
          validator: DoubleValidator { bottom: -180; top: 180; notation: DoubleValidator.StandardNotation; locale: "C" }
        }
      }
    }

    RowLayout {
      Layout.topMargin: 12
      Layout.fillWidth: true
      spacing: 16

      ColumnLayout {
        Layout.fillWidth: true
        Layout.preferredWidth: 1
        spacing: 0
        Caption { id: chanceLabel; text: strings.t("settings.probability") }
        Entry {
          id: chance
          Accessible.name: chanceLabel.text
          maximumLength: 3
          validator: IntValidator { bottom: 0; top: 100 }
        }
      }

      ColumnLayout {
        Layout.fillWidth: true
        Layout.preferredWidth: 1
        spacing: 0
        Caption { id: frequencyLabel; text: strings.t("settings.frequency") }
        Entry {
          id: frequency
          Accessible.name: frequencyLabel.text
          maximumLength: 4
          validator: IntValidator { bottom: 1; top: Snow.maximumFrequencyMinutes }
        }
      }
    }

    Body { Layout.topMargin: 14; text: strings.t("settings.ranges") }

    Rectangle { Layout.topMargin: 12; Layout.fillWidth: true; Layout.preferredHeight: 1; color: Brand.rule }

    Body { Layout.topMargin: 10; font.pixelSize: 11; text: strings.t("settings.privacy") }

    Body {
      Layout.topMargin: 12
      visible: window.saveFailed
      color: Brand.error
      text: strings.t("settings.saveFailed")
    }

    RowLayout {
      Layout.topMargin: 14
      Layout.alignment: Qt.AlignRight
      spacing: 10

      BrandButton {
        text: strings.t("settings.cancel")
        onClicked: window.dismissed()
      }

      BrandButton {
        primary: true
        text: strings.t("settings.save")
        enabled: !!window.service && !window.saving && window.valid
        onClicked: {
          window.saveFailed = false
          window.service.saveSettings({
            snowAnyway: anyway.checked,
            probability: Number(chance.text),
            frequencyMinutes: Number(frequency.text),
            latitude: window.readCoordinate(latitude),
            longitude: window.readCoordinate(longitude)
          })
        }
      }
    }

    Rectangle { Layout.topMargin: 14; Layout.fillWidth: true; Layout.preferredHeight: 2; color: Brand.ink }

    RowLayout {
      Layout.topMargin: 8
      Layout.fillWidth: true

      Text {
        Layout.fillWidth: true
        text: strings.t("settings.footer")
        color: Brand.muted
        font.family: window.ui
        font.pixelSize: 10
      }

      Text {
        text: strings.t("settings.website")
        color: Brand.muted
        font.family: window.ui
        font.pixelSize: 10
        font.underline: true
        MouseArea {
          anchors.fill: parent
          cursorShape: Qt.PointingHandCursor
          onClicked: Qt.openUrlExternally(Brand.website)
        }
      }
    }
  }
}
