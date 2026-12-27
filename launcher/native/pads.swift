// Reads controllers the way Mac games do and hands their buttons to the game, which runs in a Windows wrapper and
// sometimes misses them there. It talks only to this computer, and it ends by itself once the game is closed.
//
//   pads <port>                 the real controllers
//   pads <port> --pretend FILE  made-up ones, for tests: lines of "seconds buttons lt rt lx ly rx ry"
import AppKit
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
func send(_ slot: Int, _ hands: Hands?) {
  var bytes: [UInt8] = [0x42, 0x50, 0x41, 0x44, UInt8(slot), hands == nil ? 0 : 1]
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
  if askedToLeave() { exit(0) }
  var now = [Hands?](repeating: nil, count: 4)
  if let rows = pretend {
    let t = Date().timeIntervalSince(began)
    now[0] = rows.last { $0.0 <= t }?.1
    if let end = rows.last?.0, t > end + 1 { send(0, nil); exit(0) }
  } else {
    let here = GCController.controllers().filter { $0.extendedGamepad != nil }
    for i in 0..<4 where seats[i] != nil && !here.contains(where: { $0 === seats[i] }) { seats[i] = nil }
    for pad in here where !seats.contains(where: { $0 === pad }) { if let free = seats.firstIndex(where: { $0 == nil }) { seats[free] = pad } }
    for i in 0..<4 { if let pad = seats[i]?.extendedGamepad { now[i] = read(pad) } }
    let found = seats.compactMap { $0 }.map { $0.vendorName ?? "controller" }
    if found != names { names = found; print("controllers: \(found.isEmpty ? "none" : found.joined(separator: ", "))") }
  }
  for i in 0..<4 where now[i] != last[i] || now[i] != nil && Date().timeIntervalSince(said[i]) > 0.1 {
    if last[i] == Hands(), let h = now[i], h != last[i], pretend == nil { print("controller \(i + 1) pressed") }
    send(i, now[i]); last[i] = now[i]; said[i] = Date()
  }
}
beat.resume()

if pretend == nil {
  GCController.startWirelessControllerDiscovery {}
  var seen = false
  Timer.scheduledTimer(withTimeInterval: 5, repeats: true) { _ in
    if isGameRunning() { seen = true } else if seen || Date().timeIntervalSince(began) > 180 { exit(0) }
  }
}
NSApplication.shared.run()
