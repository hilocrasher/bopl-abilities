import { contextBridge, ipcRenderer, webUtils } from "electron";

contextBridge.exposeInMainWorld("launcher", {
  call: (name: string, ...args: unknown[]) => ipcRenderer.invoke("call", name, ...args),
  onChanged: (then: () => void) => ipcRenderer.on("changed", () => then()),
  onStep: (then: (step: string, share?: number) => void) => ipcRenderer.on("step", (_, step: string, share?: number) => then(step, share)),
  pathOf: (file: File) => webUtils.getPathForFile(file),
});
