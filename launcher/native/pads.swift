// Reads controllers the way Mac games do and hands their buttons to the game, which runs in a Windows wrapper and
// sometimes misses them there. The game answers with what the controllers should feel like. It talks only to this
// computer, and it ends by itself once the game is closed.
//
//   pads <port>                 the real controllers
//   pads <port> --pretend FILE  made-up ones, for tests: lines of "seconds buttons lt rt lx ly rx ry"
import AppKit
import CoreHaptics
import GameController

struct Hands: Equatable {
  var buttons: UInt16 = 0
  var leftTrigger: UInt8 = 0, rightTrigger: UInt8 = 0
  var leftX: Int16 = 0, leftY: Int16 = 0, rightX: Int16 = 0, rightY: Int16 = 0
}

let arguments = CommandLine.arguments
guard arguments.count > 1, let port = UInt16(arguments[1]) else { print("pads <port> [--pretend FILE]"); exit(2) }
let line = socket(AF_INET, SOCK_DGRAM, 0)
var game = sockaddr_in()
game.sin_family = sa_family_t(AF_INET)
game.sin_port = port.bigEndian
game.sin_addr.s_addr = inet_addr("127.0.0.1")

/// Only one of these may talk to the game, or a controller counts once for each of them. A new one asks the one before
/// to leave and takes its place.
let door = socket(AF_INET, SOCK_DGRAM, 0)
do {
  var place = game
  place.sin_port = (port + 1).bigEndian
  func at(_ use: (UnsafePointer<sockaddr>, socklen_t) -> Int) -> Int {
    withUnsafePointer(to: &place) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { use($0, socklen_t(MemoryLayout<sockaddr_in>.size)) } }
  }
  var tries = 0
  while at({ Int(bind(door, $0, $1)) }) != 0 {
    tries += 1
    if tries > 40 { print("another one is still here"); exit(1) }
    _ = at { sendto(line, "BYE", 3, 0, $0, $1) }
    usleep(50_000)
  }
  _ = fcntl(door, F_SETFL, O_NONBLOCK)
}
func askedToLeave() -> Bool {
  var word = [UInt8](repeating: 0, count: 8)
  return recv(door, &word, 8, 0) == 3 && word.starts(with: Array("BYE".utf8))
}

/// "BPAD", which controller, then the same numbers in the same order as Windows has them.
func send(_ slot: Int, _ hands: Hands?, sony: Bool = false) {
  var bytes: [UInt8] = [0x42, 0x50, 0x41, 0x44, UInt8(slot), hands == nil ? 0 : sony ? 2 : 1] // so the game can say triangle instead of Y
  let h = hands ?? Hands()
  bytes += [UInt8(h.buttons & 0xFF), UInt8(h.buttons >> 8), h.leftTrigger, h.rightTrigger]
  for side in [h.leftX, h.leftY, h.rightX, h.rightY] { let u = UInt16(bitPattern: side); bytes += [UInt8(u & 0xFF), UInt8(u >> 8)] }
  withUnsafePointer(to: &game) { $0.withMemoryRebound(to: sockaddr.self, capacity: 1) { _ = sendto(line, bytes, bytes.count, 0, $0, socklen_t(MemoryLayout<sockaddr_in>.size)) } }
}

func side(_ x: Float) -> Int16 { Int16(max(-1, min(1, x)) * 32767) }

func read(_ pad: GCExtendedGamepad) -> Hands {
  var h = Hands()
  let bits: [(GCControllerButtonInput?, UInt16)] = [
    (pad.dpad.up, 0x1), (pad.dpad.down, 0x2), (pad.dpad.left, 0x4), (pad.dpad.right, 0x8), (pad.buttonMenu, 0x10), (pad.buttonOptions, 0x20),
    (pad.leftThumbstickButton, 0x40), (pad.rightThumbstickButton, 0x80), (pad.leftShoulder, 0x100), (pad.rightShoulder, 0x200),
    (pad.buttonA, 0x1000), (pad.buttonB, 0x2000), (pad.buttonX, 0x4000), (pad.buttonY, 0x8000),
  ]
  for (button, bit) in bits where button?.isPressed == true { h.buttons |= bit }
  h.leftTrigger = UInt8(pad.leftTrigger.value * 255)
  h.rightTrigger = UInt8(pad.rightTrigger.value * 255)
  h.leftX = side(pad.leftThumbstick.xAxis.value); h.leftY = side(pad.leftThumbstick.yAxis.value)
  h.rightX = side(pad.rightThumbstick.xAxis.value); h.rightY = side(pad.rightThumbstick.yAxis.value)
  return h
}

// ---- what the game answers: "BFEL", which controller, two motors, two triggers (how and how strong), the light's color

struct Touch: Equatable {
  var low: UInt8 = 0, high: UInt8 = 0
  var left: UInt8 = 0, leftForce: UInt8 = 0, right: UInt8 = 0, rightForce: UInt8 = 0
  var red: UInt8 = 0, green: UInt8 = 0, blue: UInt8 = 0
}

/// One handle of a controller, or the whole controller if it can't tell them apart.
final class Motor {
  private let engine: CHHapticEngine
  private var player: CHHapticPatternPlayer?
  private var now: UInt8 = 0
  private let sharpness: Float

  init?(_ pad: GCController, _ side: GCHapticsLocality, _ sharpness: Float) {
    guard let haptics = pad.haptics, haptics.supportedLocalities.contains(side), let engine = haptics.createEngine(withLocality: side) else { return nil }
    self.engine = engine
    self.sharpness = sharpness
    engine.playsHapticsOnly = true
    engine.isAutoShutdownEnabled = false
    engine.stoppedHandler = { [weak self] _ in DispatchQueue.main.async { self?.player = nil; self?.now = 0 } }
    engine.resetHandler = { [weak self] in DispatchQueue.main.async { self?.player = nil; self?.now = 0 } }
  }

  func set(_ force: UInt8) throws {
    if force == now { return }
    if player == nil {
      try engine.start()
      let hum = CHHapticEvent(eventType: .hapticContinuous, parameters: [
        CHHapticEventParameter(parameterID: .hapticIntensity, value: 1), CHHapticEventParameter(parameterID: .hapticSharpness, value: sharpness),
      ], relativeTime: 0, duration: TimeInterval(GCHapticDurationInfinite))
      let made = try engine.makePlayer(with: CHHapticPattern(events: [hum], parameters: [
        CHHapticDynamicParameter(parameterID: .hapticIntensityControl, value: 0, relativeTime: 0),
      ]))
      try made.start(atTime: 0)
      player = made
    }
    try player?.sendParameters([CHHapticDynamicParameter(parameterID: .hapticIntensityControl, value: Float(force) / 255, relativeTime: 0)], atTime: 0)
    now = force
  }

  func stop() { try? player?.stop(atTime: 0); player = nil; now = 0; engine.stop() }
}

/// Everything one controller can do besides being pressed.
final class Skin {
  private let pad: GCController
  private var left: Motor?, right: Motor?, both: Motor?
  private var last = Touch(), broken = false, dark = true
  var heard = Date.distantPast

  init(_ pad: GCController) {
    self.pad = pad
    left = Motor(pad, .leftHandle, 0.1)
    right = Motor(pad, .rightHandle, 0.7)
    if left == nil || right == nil { left = nil; right = nil; both = Motor(pad, .default, 0.4) }
    print("\(pad.vendorName ?? "controller"): \(left != nil ? "two motors" : both != nil ? "one motor" : "no vibration")\(pad.extendedGamepad is GCDualSenseGamepad ? ", triggers" : "")\(pad.light != nil ? ", light" : "")")
  }

  func feel(_ t: Touch) {
    if !broken {
      do {
        if let both { try both.set(max(t.low, t.high)) } else { try left?.set(t.low); try right?.set(t.high) }
      } catch {
        broken = true // the buttons are more important
        print("no vibration: \(error.localizedDescription)")
      }
    }
    if let sense = pad.extendedGamepad as? GCDualSenseGamepad {
      if t.left != last.left || t.leftForce != last.leftForce { pull(sense.leftTrigger, t.left, t.leftForce) }
      if t.right != last.right || t.rightForce != last.rightForce { pull(sense.rightTrigger, t.right, t.rightForce) }
    }
    if dark || t.red != last.red || t.green != last.green || t.blue != last.blue {
      pad.light?.color = GCColor(red: Float(t.red) / 255, green: Float(t.green) / 255, blue: Float(t.blue) / 255)
      dark = false
    }
    last = t
  }

  private func pull(_ trigger: GCDualSenseAdaptiveTrigger, _ how: UInt8, _ force: UInt8) {
    switch how {
    case 1: trigger.setModeFeedbackWithStartPosition(0.1, resistiveStrength: Float(force) / 255)
    case 2: trigger.setModeWeaponWithStartPosition(0.25, endPosition: 0.6, resistiveStrength: Float(force) / 255)
    default: trigger.setModeOff()
    }
  }

  func rest() { var t = last; t.low = 0; t.high = 0; t.left = 0; t.right = 0; feel(t) }
  func stop() { rest(); left?.stop(); right?.stop(); both?.stop() }
}

var skins = [Skin?](repeating: nil, count: 4), told = [Touch?](repeating: nil, count: 4)

func hearAnswers() {
  var letter = [UInt8](repeating: 0, count: 64)
  for _ in 0..<64 {
    let size = recv(line, &letter, letter.count, MSG_DONTWAIT)
    if size <= 0 { break }
    guard size >= 14, letter.starts(with: Array("BFEL".utf8)), letter[4] < 4 else { continue }
    let i = Int(letter[4])
    let t = Touch(low: letter[5], high: letter[6], left: letter[7], leftForce: letter[8], right: letter[9], rightForce: letter[10], red: letter[11], green: letter[12], blue: letter[13])
    if pretend != nil {
      if told[i] != t { told[i] = t; print("feel \(i + 1): \(t.low) \(t.high), triggers \(t.left) \(t.leftForce) \(t.right) \(t.rightForce), light \(t.red) \(t.green) \(t.blue)") }
      continue
    }
    guard let pad = seats[i] else { continue }
    if skins[i] == nil { skins[i] = Skin(pad) }
    skins[i]?.heard = Date()
    skins[i]?.feel(t)
  }
  // Never leave somebody with a shaking controller because the game hangs or is gone.
  for i in 0..<4 { if let skin = skins[i], skin.heard != .distantPast, Date().timeIntervalSince(skin.heard) > 0.5 { skin.rest(); skin.heard = .distantPast } }
}

func leave() -> Never {
  for skin in skins { skin?.stop() }
  exit(0)
}

func isGameRunning() -> Bool {
  let look = Process()
  look.executableURL = URL(fileURLWithPath: "/usr/bin/pgrep")
  look.arguments = ["-f", #"^([A-Za-z]:[^ ].*\\)?BoplBattle[.]exe"#]
  look.standardOutput = FileHandle.nullDevice
  guard (try? look.run()) != nil else { return true }
  look.waitUntilExit()
  return look.terminationStatus == 0
}

setvbuf(stdout, nil, _IOLBF, 0)
NSApplication.shared.setActivationPolicy(.prohibited)
GCController.shouldMonitorBackgroundEvents = true // the game is in front, not this

let began = Date()
var pretend: [(Double, Hands)]?
if arguments.count > 3, arguments[2] == "--pretend", let text = try? String(contentsOfFile: arguments[3], encoding: .utf8) {
  pretend = text.split(separator: "\n").compactMap { row in
    let n = row.split(separator: " ").compactMap { Double($0) }
    guard n.count == 8 else { return nil }
    return (n[0], Hands(buttons: UInt16(n[1]), leftTrigger: UInt8(n[2] * 255), rightTrigger: UInt8(n[3] * 255), leftX: side(Float(n[4])), leftY: side(Float(n[5])), rightX: side(Float(n[6])), rightY: side(Float(n[7]))))
  }
}

// Whoever has a number keeps it, also when somebody else's controller goes to sleep.
var seats = [GCController?](repeating: nil, count: 4)
var last = [Hands?](repeating: nil, count: 4), said = [Date](repeating: .distantPast, count: 4), names: [String] = []
let beat = DispatchSource.makeTimerSource(queue: .main)
beat.schedule(deadline: .now(), repeating: .milliseconds(4), leeway: .milliseconds(1))
beat.setEventHandler {
  if askedToLeave() { leave() }
  hearAnswers()
  var now = [Hands?](repeating: nil, count: 4)
  if let rows = pretend {
    let t = Date().timeIntervalSince(began)
    now[0] = rows.last { $0.0 <= t }?.1
    if let end = rows.last?.0, t > end + 1 { send(0, nil); exit(0) }
  } else {
    let here = GCController.controllers().filter { $0.extendedGamepad != nil }
    for i in 0..<4 where seats[i] != nil && !here.contains(where: { $0 === seats[i] }) { seats[i] = nil; skins[i]?.stop(); skins[i] = nil }
    for pad in here where !seats.contains(where: { $0 === pad }) { if let free = seats.firstIndex(where: { $0 == nil }) { seats[free] = pad } }
    for i in 0..<4 { if let pad = seats[i]?.extendedGamepad { now[i] = read(pad) } }
    let found = seats.compactMap { $0 }.map { $0.vendorName ?? "controller" }
    if found != names { names = found; print("controllers: \(found.isEmpty ? "none" : found.joined(separator: ", "))") }
  }
  for i in 0..<4 where now[i] != last[i] || now[i] != nil && Date().timeIntervalSince(said[i]) > 0.1 {
    if last[i] == Hands(), let h = now[i], h != last[i], pretend == nil { print("controller \(i + 1) pressed") }
    send(i, now[i], sony: seats[i]?.extendedGamepad is GCDualSenseGamepad || seats[i]?.extendedGamepad is GCDualShockGamepad || pretend != nil); last[i] = now[i]; said[i] = Date()
  }
}
beat.resume()

if pretend == nil {
  GCController.startWirelessControllerDiscovery {}
  var seen = false
  Timer.scheduledTimer(withTimeInterval: 5, repeats: true) { _ in
    if isGameRunning() { seen = true } else if seen || Date().timeIntervalSince(began) > 180 { leave() }
  }
}
NSApplication.shared.run()
