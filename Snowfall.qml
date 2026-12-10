import QtQuick

Item {
  id: snow

  required property int density

  readonly property int flakeLimit: Math.min(360, Math.ceil(width * density / 14))
  readonly property int maxPileHeight: 5
  readonly property real meltInterval: 30
  readonly property var pile: new Uint8Array(Math.ceil(width))

  property real spawnCredit: 0
  property real meltElapsed: 0
  property real phase: 0

  function settle(column) {
    if (column < 0 || column >= pile.length || pile[column] >= maxPileHeight)
      return

    pile[column]++
    settledSnow.requestPaint()
  }

  function melt() {
    let changed = false
    for (let column = 0; column < pile.length; column++) {
      if (pile[column] > 0) {
        pile[column]--
        changed = true
      }
    }
    if (changed)
      settledSnow.requestPaint()
  }

  function advance(seconds) {
    phase += seconds
    meltElapsed += seconds
    if (meltElapsed >= meltInterval) {
      meltElapsed -= meltInterval
      melt()
    }

    spawnCredit += flakeLimit * seconds / 9
    let births = Math.floor(spawnCredit)
    spawnCredit -= births

    for (let i = 0; i < flakes.count; i++) {
      const flake = flakes.itemAt(i) as Flake
      if (flake.falling) {
        flake.y += flake.speed * seconds
        flake.x += Math.sin(phase * 1.4 + flake.phaseOffset) * flake.drift * seconds
        if (flake.x < -flake.width)
          flake.x += width + flake.width
        else if (flake.x > width)
          flake.x -= width + flake.width

        const column = Math.floor(flake.x + flake.width / 2)
        const localDepth = pile[column] || 0
        if (flake.y + flake.height >= height - localDepth) {
          settle(column)
          flake.falling = false
        }
      }

      if (!flake.falling && births > 0) {
        flake.width = 1.8 + Math.random() * 3.8
        flake.x = Math.random() * width
        flake.y = -flake.height
        flake.speed = (0.075 + Math.random() * 0.105) * height
        flake.phaseOffset = Math.random() * Math.PI * 2
        flake.drift = 8 + Math.random() * 30
        flake.falling = true
        births--
      }
    }
  }

  FrameAnimation {
    running: snow.visible && snow.width > 0 && snow.height > 0
    onTriggered: snow.advance(Math.min(frameTime, 0.05))
  }

  Canvas {
    id: settledSnow

    anchors { left: parent.left; right: parent.right; bottom: parent.bottom }
    height: snow.maxPileHeight

    onPaint: {
      const context = getContext("2d")
      const pile = snow.pile
      context.clearRect(0, 0, width, height)
      context.fillStyle = "#e5f4ff"

      let start = 0
      while (start < pile.length) {
        const depth = pile[start]
        let end = start + 1
        while (end < pile.length && pile[end] === depth)
          end++
        if (depth > 0)
          context.fillRect(start, height - depth, end - start, depth)
        start = end
      }
    }
  }

  Repeater {
    id: flakes
    model: snow.flakeLimit

    Flake {}
  }

  component Flake: Rectangle {
    property bool falling: false
    property real speed: 0
    property real phaseOffset: 0
    property real drift: 0

    visible: falling
    height: width
    radius: width / 2
    color: "#eff8ff"
    border.color: "#80405672"
    border.width: 0.6
    antialiasing: true
  }
}
