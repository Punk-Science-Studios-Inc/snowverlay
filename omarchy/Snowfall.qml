import QtQuick
import "Snow.js" as Snow
import "Brand.js" as Brand

Item {
  id: snow

  required property int density
  // Set when the snowfall has run its time: no new flakes start, falling flakes land,
  // then the snow fades out and finished() is emitted once.
  property bool ending: false

  readonly property int flakeLimit: Math.min(Snow.simulation.maxFlakes,
    Math.ceil(width * density / Snow.simulation.flakeWidthDivisor))
  readonly property int maxPileHeight: Snow.simulation.pileMaxPixels
  readonly property real meltInterval: Snow.simulation.meltSeconds
  readonly property var pile: new Uint8Array(Math.ceil(width))

  property real spawnCredit: 0
  property real meltElapsed: 0
  property real phase: 0
  property real endElapsed: 0
  property real fadeElapsed: 0
  readonly property bool done: ending && fadeElapsed >= Snow.simulation.fadeSeconds

  signal finished

  opacity: Math.max(0, Math.min(1, 1 - fadeElapsed / Snow.simulation.fadeSeconds))
  onEndingChanged: {
    endElapsed = 0
    fadeElapsed = 0
  }
  onDoneChanged: {
    if (done)
      finished()
  }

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

    let births = 0
    if (!ending) {
      spawnCredit += flakeLimit * seconds / Snow.simulation.spawnSeconds
      births = Math.floor(spawnCredit)
      spawnCredit -= births
    }

    let anyFalling = false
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
      if (flake.falling)
        anyFalling = true
    }

    if (ending) {
      endElapsed += seconds
      if (fadeElapsed > 0 || endElapsed >= Snow.simulation.drainMaxSeconds || !anyFalling)
        fadeElapsed = Math.min(Snow.simulation.fadeSeconds, fadeElapsed + seconds)
    }
  }

  FrameAnimation {
    running: snow.visible && snow.width > 0 && snow.height > 0
    onTriggered: snow.advance(Math.min(frameTime, Snow.simulation.maxFrameSeconds))
  }

  Canvas {
    id: settledSnow

    anchors { left: parent.left; right: parent.right; bottom: parent.bottom }
    height: snow.maxPileHeight

    onPaint: {
      const context = getContext("2d")
      const pile = snow.pile
      context.clearRect(0, 0, width, height)
      context.fillStyle = Brand.pile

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
    color: Brand.flake
    border.color: Brand.flakeEdge
    border.width: 0.6
    antialiasing: true
  }
}
