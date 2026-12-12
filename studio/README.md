# DFID Studio · Stage I

Studio is the interactive 3D assembly viewer for [DFID](../README.md). Use it to answer three questions about a component. What does it do? Which part of its behavior has been studied? Where are the code and results?

[Component and study index](COVERAGE.md) · [Maintenance and validation](MAINTENANCE.md) · [Science overview](../docs/RESEARCH-MOCKUP.md)

## Start Studio

Use a local checkout and a browser with WebGL. The model illustrates how components relate to one another. Only the linked studies supply measurements or simulated results. The checkout includes Three.js and a saved evidence snapshot. Studio works independently of the console simulator and optional reference repositories.

**Offline.** Open [index.html](index.html) from the local filesystem. Keep the directory structure intact so that links to code, reports and data resolve. The GitHub file view displays the HTML source. The offline viewer reads the saved metrics while its source links open the files in the current checkout.

**Live on this computer.** From the DFID root, run the following command and open [localhost](http://127.0.0.1:8765/). Keep the terminal open. Press Ctrl+C in that terminal to stop the server.

```sh
python3 studio/studio.py
```

**Local network.** Bind to the server's LAN address. The example below uses an illustrative private address. Substitute the host's current address in both the command and the browser URL.

```sh
python3 studio/studio.py --host 192.168.100.203 --port 8765
```

Open `http://192.168.100.203:8765/` on a second device. The server serves the viewer, mapped source files, protocols, tests and reports to clients that can reach that address. The loopback and LAN commands start separate listeners.

## First inspection

1. Select **Detector array** and choose **Explore 5 components**. The tree now lists the parts of this assembly.
2. Select **Photosensitive tiles**. Switch **Field sampling** between 16 × 16, 32 × 32 and 64 × 64. The texture shows the sampling grid. The inspector reads the corresponding error from the archived C3 Gaussian cloud simulation.
3. Scroll down the inspector. Follow **Code** to the allocation and scene logic, **Test** to the regression checks and **Archived result** to the JSON. The [C3 example](COVERAGE.md#read-the-detector-panel) explains why the number beside the grid and the bars answer different questions.
4. Choose **Corner retainers**. The inspector describes their mechanical role and shows the design basis. The detector experiment covers sampling, leaving the fasteners outside its scope.
5. Press Escape to return. Change **Memory architecture** to **Near-bank microcode**, choose **Inspect memory** and press **Explode**. Select the controller, local engines and bank carrier in turn. They share the M07 placement model. **Full model** returns to the instrument.

## Controls

| Task | Interaction |
|---|---|
| Orbit, pan and zoom | Drag to orbit. Right-drag or Shift-drag to pan. Scroll or pinch to zoom. |
| Keyboard navigation | Focus the viewport. Use arrows to orbit, Shift + arrows to pan and + or − to zoom. Tab through the tree and buttons. |
| Enter or leave an assembly | Double-click an assembly or use **Explore components**. Use **All assemblies**, the parent button or Escape to return. |
| Inspect one object | **Focus** frames the selection. **Isolate** hides its neighbors. Double-clicking a component also isolates it. **Exit solo** returns to the current level. |
| Separate objects | The slider adjusts spacing. **Explode** moves it to the maximum. **Detach** places the selection on a separate row. **Attach** returns it. |
| Restore the view | The eye controls visibility. **Show all parts** clears visibility filters. **Assemble** also returns detached parts and closes the gaps at the current level. **Fit view** resets the camera. |
| See internal parts | **X-ray** fades surrounding objects. **Research** colors each component by the type of linked evidence. Use the legend and inspector together. |

## Read the workspaces

| Workspace | What to look for |
|---|---|
| **3D model** | The optical head, acquisition path and external compute station. The inspector gives the component role, assembly limits and next design step. Geometry and removal paths are illustrative. |
| **System graph** | Support relationships and intended transfers of light and data. Dashed nodes mark functions outside the 3D assembly. Select a study button to open its evidence below the graph. |
| **Coverage** | Counts for the selected memory variant, record warnings across both variants and a component list by assembly. Expand a row and select a component to open its 3D view. |
| **Design review** | System-wide limitations and proposed engineering changes for both variants. Selecting a part can switch the memory architecture. |

**Local snapshot** identifies the offline baseline. **Local data · live** means the viewer received the server's latest read of local files. It polls every ten seconds. **Last snapshot** means a refresh failed and the viewer is showing the last loaded data. The [maintenance guide](MAINTENANCE.md) explains change flags, archive integrity and recovery.

## Troubleshooting

| Symptom | Check |
|---|---|
| A second device cannot connect | Confirm the server is listening on its LAN address and the browser uses the same port. Check the host firewall and Wi-Fi client isolation. Verify access from the second device. |
| The port is busy | Reuse the running viewer or select another port with `--port 8766` and update the browser URL. |
| The viewport is empty | Check WebGL availability. Use **All assemblies**, **Show all parts** and **Fit view** to clear a close-up or hidden selection. The tree and records also work through the inspector. |
| The offline grid or links look old | Compare against the live viewer. Check the snapshot before replacing it. File links resolve against the local checkout. |
| A study shows a failed screen | Read the study scope and linked report. The A1 archive preserves a failed timing prediction. This is a valid research outcome. |
