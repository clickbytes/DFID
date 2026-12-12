const byId = id => document.getElementById(id)
const canvas = document.querySelector('canvas')
const scene = new THREE.Scene()
const assemblies = buildInstrument(scene)
let parts = assemblies
let opened = null
let overview
const camera = new THREE.OrthographicCamera(-1, 1, 1, -1, .1, 300)
let renderer
try {
  renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true })
  renderer.setPixelRatio(Math.min(devicePixelRatio, 2))
} catch {
  canvas.insertAdjacentHTML('afterend', '<p style="position:absolute;top:24%;padding:20px">Enable WebGL to explore the 3D model. Research records are available in the assembly tree.</p>')
}
scene.add(new THREE.HemisphereLight(0xe4f3ff, 0x8799bc, 1.55))
function lamp(x,y,z,color,intensity) {
  const light = new THREE.DirectionalLight(color, intensity)
  light.position.set(x,y,z)
  scene.add(light)
}
lamp(-3,6,3,0xfff6e8,2.1)
lamp(2,2,-4,0xa9d9ff,2.7)
lamp(-4,-2,0,0xaccaff,.6)
const floor = new THREE.GridHelper(80, 80, 0x537a97, 0x46647d)
floor.position.y = -2.35
floor.material.transparent = true
floor.material.opacity = .22
scene.add(floor)

let data = offlineData
let current = parts.find(part => part.study === 'C3')
let isolated = false
let memoryOnly = false
let xray = false
let research = false
let spread = Number(byId('spread').value) / 100
let zoom = 1
let yaw = -.74
let pitch = .47
const target = new THREE.Vector3()
const direction = new THREE.Vector3()
const hidden = new Set()
const detached = new Set()
const ray = new THREE.Raycaster()
const pointer = new THREE.Vector2()
const tooltip = byId('tooltip')
const studyColors = {
  'Synthetic': 0x25d1c6, 'CPU study': 0xff9f40, 'Concept': 0x8290a1,
  'Cost model': 0xb390ff, 'Analysis': 0x67a8ff
}

function drift(key) {
  const record = data[key]
  const saved = offlineData[key]
  return Object.keys(record.hashes).filter(file => record.hashes[file] !== saved?.hashes[file])
}

function element(tag, text, parent, className = '') {
  const node = document.createElement(tag)
  node.textContent = text
  node.className = className
  parent.append(node)
  return node
}

const detector = assemblies.find(item => item.id === 'detector')
const sensor = detector.components.find(item => item.id === 'detector.pixels')
const grid = document.createElement('canvas')
const texture = new THREE.CanvasTexture(grid)
texture.colorSpace = THREE.SRGBColorSpace
sensor.meshes[0].material.map = texture

function drawSamplingGrid() {
  const grids = data.C3.grids || {}
  const selector = byId('gridSize')
  const selected = selector.value
  selector.replaceChildren()
  for (const side of Object.keys(grids)) {
    element('option', side + ' × ' + side, selector).value = side
  }
  if (selected in grids) selector.value = selected
  const side = Number(selector.value)
  grid.width = grid.height = 1024
  const ctx = grid.getContext('2d')
  ctx.fillStyle = '#081a30'
  ctx.fillRect(0, 0, grid.width, grid.height)
  const step = grid.width / side
  const finish = ctx.createLinearGradient(0, 0, grid.width, grid.height)
  finish.addColorStop(0, '#1a3254')
  finish.addColorStop(.52, '#368eb7')
  finish.addColorStop(1, '#153965')
  ctx.fillStyle = finish
  for (let x = 0; x < side; x++) {
    for (let y = 0; y < side; y++) ctx.fillRect(x*step, y*step, step-2, step-2)
  }
  texture.needsUpdate = true
  byId('gridError').textContent = side ? 'Mean RMSE · ' + grids[side].toFixed(6) : ''
}
byId('gridSize').onchange = () => {
  drawSamplingGrid()
  render()
}

function inspect() {
  byId('sampling').hidden = current.study !== 'C3' || !data.C3.grids
  byId('section').textContent = current.section
  byId('name').textContent = current.name
  byId('description').textContent = current.role
  const parent = current.parent || current
  byId('check').textContent = parent.check
  byId('next').textContent = parent.next
  byId('openParts').textContent = current.parent ? '← ' + parent.name : 'Explore ' + parent.components.length + ' components →'
  byId('details').querySelector('h2').textContent = current.parent ? parent.name + ' · limits' : 'Model limits'
  byId('partId').textContent = current.code
  byId('marker').firstElementChild.textContent = current.name
  showStudy(byId('evidence'), current.study)
  for (const button of document.querySelectorAll('[data-part]')) {
    button.setAttribute('aria-current', button.dataset.part === current.id)
  }
}

function showStudy(panel, key) {
  const {kind, title, scope, report} = data[key]
  panel.replaceChildren()
  const label = kind === 'Analysis' ? 'Related calculation' : key === 'design' ? 'Design basis' : 'Study ' + key
  const heading = element('div', label, panel, 'study')
  element('span', kind, heading)
  element('h2', title, panel)
  element('p', scope, panel)
  const result = data[key]
  for (const error of result.errors) element('p', error, panel, 'warning')
  const changed = drift(key)
  if (changed.length) element('p', 'Changed since snapshot · ' + changed.join(', '), panel, 'warning')
  if (result.rows.length) {
    if (key === 'M07') {
      element('p', 'Bank budget per tile · ' + result.budget.toLocaleString('en-US') + ' B', panel)
    }
    const max = Math.max(result.budget || 0, ...result.rows.map(([,value]) => Math.abs(value)))
    for (const [label, value] of result.rows) {
      const row = element('div', label, panel, 'metric')
      if (typeof value === 'boolean') {
        element('b', value ? 'Passed' : 'Failed', row, value ? '' : 'fail')
        continue
      }
      let display = value.toFixed(5)
      if (key === 'M06' || key === 'C6') display = value.toFixed(2) + '%'
      if (key === 'M07') display = value.toLocaleString('en-US') + ' B'
      const exceeded = key === 'M07' && value > result.budget
      element('b', display, row, exceeded || value < 0 ? 'negative' : '')
      const bar = element('i', '', row, exceeded || value < 0 ? 'negative' : '')
      const width = max ? Math.abs(value) / max * 100 : 0
      if (key === 'M07') {
        row.classList.add('capacity')
        row.style.setProperty('--limit', (result.budget / max * 100) + '%')
      }
      if (key === 'C3') bar.style.left = (value < 0 ? 50 - width/2 : 50) + '%'
      bar.style.width = (key === 'C3' ? width/2 : width) + '%'
    }
    if (typeof result.passed === 'boolean') {
      element('p', result.passed ? 'Study screen passed.' : 'Study screen failed.', panel)
    }
  }
  function link(label, path) {
    const anchor = element('a', label + ' ↗', panel)
    anchor.href = '../' + path
    anchor.target = '_blank'
    anchor.rel = 'noopener'
  }
  link('Report · ' + report.split('/').pop(), report)
  if (result.finding) link('Related finding · ' + result.finding, 'FINDINGS.md')
  if (result.code) {
    for (const path of result.code) link('Code · ' + path.split('/').pop(), path)
    link('Test · ' + result.test.split('/').pop(), result.test)
    link('Protocol', result.protocol)
    if (result.rows.length) link('Archived result · ' + result.hashes[result.result].slice(0, 10), result.result)
  }
  if (key === 'M07') {
    link('Microcode concept', 'docs/COMPUTE.md')
    link('Placement rules', 'docs/PLACEMENT.md')
  }
  if (key === 'C6') {
    link('Temporal reconstruction', 'docs/TEMPORAL-RECONSTRUCTION.md')
    link('Fingerprint comparison', 'docs/FINGERPRINTS.md')
  }
}

let activeStudy
function switchView(name) {
  for (const button of document.querySelectorAll('[data-view]')) {
    button.setAttribute('aria-pressed', button.dataset.view === name)
  }
  if (name === 'model' && matchMedia('(max-width: 900px)').matches) {
    byId('stage').scrollIntoView({block: 'nearest'})
  }
  byId('graph').hidden = name !== 'graph'
  byId('coverage').hidden = name !== 'coverage'
  byId('review').hidden = name !== 'review'
  for (const child of byId('stage').children) {
    if (!child.classList.contains('sheet')) child.inert = name !== 'model'
  }
  tooltip.hidden = true
}
for (const button of document.querySelectorAll('[data-view]')) {
  button.onclick = () => switchView(button.dataset.view)
}

function partButton(parent, part) {
  const button = element('button', part.name, parent)
  button.dataset.part = part.id
  button.onclick = () => {
    if (opened) leaveAssembly()
    if (part.variant && !enabled(part)) changeMemory(part.variant)
    select(part)
    if (matchMedia('(max-width: 900px)').matches) {
      document.querySelector('aside').scrollIntoView({ block: 'start' })
    }
  }
}

function drawGraph() {
  const graph = byId('flows')
  graph.replaceChildren()
  let path
  function lane(name) {
    path = element('section', '', graph, 'path')
    element('h3', name, path)
  }
  function chain(...nodes) {
    const row = element('div', '', path)
    for (const node of nodes) {
      const part = assemblies.find(item => item.id === node)
      if (part) partButton(row, part)
      else if (node === '→' || node === '↔') element('span', node, row, 'arrow')
      else if (node.startsWith('~')) element('span', node.slice(1), row, 'pending')
      else element('span', node, row, /^[A-Z]{2,}/.test(node) ? 'product' : '')
    }
  }
  function studyButton(label, key) {
    const button = element('button', label + ' ↓', path.lastElementChild, 'studyLink')
    button.onclick = () => {
      activeStudy = key
      const panel = byId('workload')
      panel.hidden = false
      showStudy(panel, key)
      panel.scrollIntoView({ block: 'nearest' })
    }
  }
  lane('Mechanical support')
  chain('truss', 'supports', 'hood', 'shell', 'primary', 'secondary', 'guide')
  chain('rack', 'houses', 'cpu', byId('memory').value === 'local' ? 'banks' : 'ram')

  lane('Optical path · light and calibration')
  chain('Sky', '→', 'hood', '→', 'primary', '→', 'secondary', '→', 'relay')
  chain('lamp', '→', '~Reference injection', '→', 'relay')
  chain('relay', '→', 'sampler', '→', 'grating', '→', '~Camera optics', '→', 'detector')
  chain('guide', '→', '~Pointing control', '→', '~Mount')

  lane('Readout and host · off-instrument processing')
  chain('detector', '→', 'readout', '→', 'RAW', '→', '~Immutable store')
  chain('RAW + calibration', '→', 'cpu', '→', 'OBS')
  chain('cpu', '↔', '~GPU + device memory')
  if (byId('memory').value === 'local') {
    lane('Optional near-bank execution · proposed control path')
    chain('cpu', '→', 'control', '→', 'engines', '↔', 'banks')
    chain('Rejected tile', '→', 'cpu')
    studyButton('M07 · Capacity', 'M07')
    chain('Staged update', '→', '~Version check', '→', 'Derived data')
  } else {
    chain('cpu', '↔', 'ram')
    studyButton('A1 · CPU layouts', 'A1')
  }

  lane('Science products · synthetic studies')
  chain('OBS + constraints', '→', 'LC · inferred emission states')
  studyButton('S03 · Depth', 'S03')
  chain('LC + dynamics', '→', 'HIST / REF / FORE')
  studyButton('C6 · Forecast', 'C6')
  chain('Matched features, epochs and covariance', '→', 'FP · comparison')
  studyButton('S06 · Ranking', 'S06')
  element('p', 'Dashed nodes represent functions outside the 3D assembly. Arrows indicate intended transfers. Studies use separate synthetic inputs.', graph)
}

function drawCoverage() {
  const active = assemblies.filter(enabled)
  const components = active.flatMap(parent => parent.components)
  const studies = new Set(components.map(item => item.study))
  const software = components.filter(item => data[item.study].code)
  const analysis = components.filter(item => data[item.study].kind === 'Analysis')
  const totals = byId('totals')
  totals.replaceChildren()
  byId('coverageSummary').textContent = active.length + ' assemblies · ' + components.length +
    ' components · ' + [...studies].filter(key => data[key].code).length + ' distinct simulator studies'
  function total(label, count) {
    const tile = element('div', '', totals)
    element('strong', count, tile)
    element('small', label, tile)
  }
  total('Code linked', software.length)
  total('Analysis only', analysis.length)
  total('Design only', components.length - software.length - analysis.length)

  const integrity = byId('integrity')
  integrity.replaceChildren()
  element('h3', 'Study records · both variants', integrity)
  for (const [key, record] of Object.entries(data)) {
    const changes = drift(key)
    if (!record.errors.length && !changes.length && record.passed !== false) continue
    const issues = [...record.errors]
    if (changes.length) issues.push('Changed since snapshot · ' + changes.join(', '))
    if (record.passed === false) issues.push('Archived screen failed')
    element('p', key + ' · ' + issues.join(' · '), integrity, 'warning')
  }
  if (integrity.childElementCount === 1) element('p', 'No flags in the loaded records.', integrity)

  const mapped = byId('mapped')
  mapped.replaceChildren()
  for (const parent of active) {
    const group = element('details', '', mapped)
    const summary = element('summary', parent.name, group)
    const linked = parent.components.filter(item => data[item.study].code).length
    element('span', linked + ' / ' + parent.components.length + ' linked', summary)
    for (const component of parent.components) {
      const row = element('div', '', group, 'mapping')
      const button = element('button', component.name, row)
      button.onclick = () => {
        enterAssembly(parent, component)
        byId('stage').scrollIntoView({block: 'nearest'})
      }
      const record = data[component.study]
      const label = record.code ? component.study : record.finding || 'Design'
      element('small', label + ' · ' + record.kind, row)
    }
  }
  const science = byId('science')
  science.replaceChildren()
  for (const key of ['S03', 'C6', 'S06']) {
    const button = element('button', key + ' · ' + data[key].title, science)
    button.onclick = () => {
      const panel = byId('coverageStudy')
      panel.hidden = false
      showStudy(panel, key)
      panel.scrollIntoView({block: 'nearest'})
    }
  }
  byId('coverageStudy').hidden = true
}

function drawReview() {
  const list = byId('issues')
  function issue(title, check, next, part) {
    const row = element('div', '', list, 'issue')
    if (part) partButton(row, part)
    else element('h4', title, row)
    element('p', check, row)
    element('p', next, row)
  }
  element('h3', 'Across the system', list)
  for (const topic of reviewTopics) issue(...topic)
  let previous
  const ordered = [...parts].sort((a, b) => Number(a.variant === 'local') - Number(b.variant === 'local'))
  for (const part of ordered) {
    const section = part.variant === 'local' ? 'Optional near-bank memory' : part.section
    if (section !== previous) element('h3', section, list)
    previous = section
    issue(part.name, part.check, part.next, part)
  }
}

function enabled(part) {
  return !part.variant || part.variant === byId('memory').value
}
function changeMemory(variant) {
  if (opened) leaveAssembly()
  byId('memory').value = variant
  for (const part of parts) {
    part.row.hidden = !enabled(part)
    if (part.variant) {
      hidden.delete(part)
      detached.delete(part)
    }
  }
  byId('workload').hidden = true
  activeStudy = null
  drawGraph()
  drawCoverage()
  select(parts.find(part => part.variant === variant))
  fit()
  render()
}
byId('memory').onchange = event => changeMemory(event.target.value)

async function refreshEvidence() {
  try {
    const response = await fetch('/evidence.json', { cache: 'no-store' })
    if (!response.ok) throw Error()
    const next = await response.json()
    const changed = JSON.stringify(data) !== JSON.stringify(next)
    for (const key of Object.keys(offlineData)) {
      if (!Array.isArray(next[key]?.errors) || !next[key].hashes) throw Error()
    }
    data = next
    byId('source').textContent = 'Local data · live'
    if (changed) {
      drawSamplingGrid()
      inspect()
      drawCoverage()
      update(false)
      if (activeStudy) showStudy(byId('workload'), activeStudy)
    }
  } catch {
    byId('source').textContent = 'Last snapshot'
  }
  setTimeout(refreshEvidence, 10000)
}
if (location.protocol !== 'file:') refreshEvidence()

byId('memoryView').onclick = () => {
  if (opened) leaveAssembly()
  switchView('model')
  memoryOnly = !memoryOnly
  isolated = false
  if (memoryOnly) {
    for (const part of parts) {
      if (part.variant) {
        hidden.delete(part)
        detached.delete(part)
      }
    }
    yaw = -1.02
    pitch = .29
    select(parts.find(part => part.variant === byId('memory').value))
  }
  update(true)
}
function visible(part) {
  if (!enabled(part)) return false
  if (isolated) return current === part
  if (memoryOnly && !part.variant) return false
  return !hidden.has(part)
}
function select(part) {
  const exitMemory = memoryOnly && !part.variant
  if (exitMemory) memoryOnly = false
  current = part
  document.querySelector("aside").scrollTop = 0
  hidden.delete(part)
  inspect()
  update(isolated || exitMemory)
}
function drawTree() {
  byId('tree').replaceChildren()
  byId('back').hidden = !opened
  let section
  for (const part of parts) {
    if (!section || section.firstChild.textContent !== part.section) {
      section = element('details', '', byId('tree'))
      section.open = true
      element('summary', part.section, section)
    }
    part.row = element('div', '', section, 'row')
    part.row.hidden = !enabled(part)
    part.button = element('button', part.name, part.row)
    part.button.onclick = () => select(part)
    part.eye = element('button', '', part.row, 'eye')
    part.eye.innerHTML = '<svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" aria-hidden="true"><path d="M2 12Q12 -3 22 12Q12 27 2 12Z"/><circle cx="12" cy="12" r="3"/><path class="slash" d="M3 3L21 21"/></svg>'
    part.eye.onclick = () => {
      switchView('model')
      const wasVisible = visible(part)
      if (!part.variant) memoryOnly = false
      isolated = false
      if (wasVisible) hidden.add(part)
      else hidden.delete(part)
      if (!parts.some(visible)) hidden.delete(part)
      update(true)
    }
    for (const mesh of part.meshes) mesh.userData.part = part
  }
}

function enterAssembly(parent, component = parent.components.find(item => item.study !== 'design') || parent.components[0]) {
  if (opened) leaveAssembly()
  cancelAnimationFrame(animation)
  overview = {spread, yaw, pitch, memoryOnly}
  opened = parent
  isolated = memoryOnly = false
  for (const assembly of assemblies) assembly.group.visible = assembly === parent
  parent.group.position.set(0, 0, 0)
  parts = parent.components
  spread = .75
  yaw = -.68
  pitch = .4
  drawTree()
  switchView('model')
  select(component)
  resize()
}

function leaveAssembly() {
  if (!opened) return
  cancelAnimationFrame(animation)
  for (const part of parts) {
    part.group.position.set(0, 0, 0)
    part.group.visible = true
    hidden.delete(part)
    detached.delete(part)
  }
  spread = overview.spread
  yaw = overview.yaw
  pitch = overview.pitch
  memoryOnly = overview.memoryOnly
  isolated = false
  parts = assemblies
  const parent = opened
  opened = null
  drawTree()
  select(parent)
  resize()
}
byId('back').onclick = leaveAssembly
byId('openParts').onclick = () => {
  if (current.parent) leaveAssembly()
  else enterAssembly(current)
}
document.addEventListener('keydown', event => {
  if (event.key === 'Escape' && !document.querySelector('dialog').open) leaveAssembly()
})

const treatments = new Map()
function materialFor(original, mode, faded) {
  const key = [original.uuid,mode,faded].join()
  if (!treatments.has(key)) {
    const material = original.clone()
    if (mode && material.emissive) {
      material.color.set(mode)
      material.envMap = null
      material.emissive.set(mode).multiplyScalar(.16)
    }
    if (faded) {
      material.transparent = true
      material.opacity = .11
      material.depthWrite = false
    }
    treatments.set(key, material)
  }
  return treatments.get(key)
}
function update(refit) {
  let count = 0
  for (const part of parts) {
    const active = part === current
    const shown = visible(part)
    if (shown) count++
    part.row.classList.toggle('active', active)
    part.row.classList.toggle('invisible', !shown)
    part.button.setAttribute('aria-current', active)
    part.eye.title = (shown ? 'Hide ' : 'Show ') + part.name
    part.eye.setAttribute('aria-pressed', shown)
    part.eye.querySelector('.slash').style.display = shown ? 'none' : ''
    part.group.visible = shown
    for (const object of part.meshes) {
      const mode = research ? studyColors[data[object.userData.study].kind] : null
      object.material = materialFor(object.userData.original, mode, xray && !active)
    }
  }
  byId('memoryView').setAttribute('aria-pressed', memoryOnly)
  byId('memoryView').textContent = memoryOnly ? 'Full model' : 'Inspect memory'
  byId('count').textContent = count + ' / ' + parts.filter(enabled).length
  byId('isolate').textContent = isolated ? 'Exit solo' : 'Isolate'
  byId('removePart').textContent = detached.has(current) ? 'Attach' : 'Detach'
  byId('xray').setAttribute('aria-pressed', xray)
  byId('research').setAttribute('aria-pressed', research)
  byId('legend').hidden = !research
  place()
  if (refit) fit()
  render()
}

function place() {
  const removed = parts.filter(item => detached.has(item))
  for (const part of parts) {
    part.group.position.copy(part.offset).multiplyScalar(spread)
    if (memoryOnly && part.variant === 'local') {
      // Separate the two layers vertically in the close-up so the packages stay visible.
      const lift = { banks: 0, engines: .9, control: 1.8 }
      part.group.position.set(0, lift[part.id] * spread, 0)
    }
    if (detached.has(part)) {
      // Arrange removed parts on a separate row in assembly order.
      const slot = removed.indexOf(part)
      const x = (slot - (removed.length-1)/2)*4
      part.group.position.set(x, 8, 0).sub(part.center)
    }
  }
  byId('spread').value = Math.round(spread * 100)
  document.querySelector('output').value = byId('spread').value + '%'
}

function orient() {
  direction.set(Math.sin(yaw) * Math.cos(pitch), Math.sin(pitch), Math.cos(yaw) * Math.cos(pitch))
  camera.position.copy(target).addScaledVector(direction, 90)
  camera.lookAt(target)
  camera.updateMatrixWorld()
}
function fit(only) {
  orient()
  const bounds = new THREE.Box3()
  for (const part of parts) {
    if (!visible(part) || (only && part !== only)) continue
    for (const child of part.meshes) {
      child.updateWorldMatrix(true, false)
      const matrix = new THREE.Matrix4().multiplyMatrices(camera.matrixWorldInverse, child.matrixWorld)
      if (!child.geometry.boundingBox) child.geometry.computeBoundingBox()
      bounds.union(child.geometry.boundingBox.clone().applyMatrix4(matrix))
    }
  }
  const center = bounds.getCenter(new THREE.Vector3())
  target.copy(center.applyMatrix4(camera.matrixWorld))
  const size = bounds.getSize(new THREE.Vector3())
  const width = canvas.clientWidth
  const height = canvas.clientHeight
  zoom = Math.min(width * .91 / size.x, (height - 216) / size.y)
}
function markSelection() {
  const marker = byId('marker')
  const point = current.center.clone().add(current.group.position).project(camera)
  const x = (1 + point.x) * canvas.clientWidth / 2
  const y = (1 - point.y) * canvas.clientHeight / 2
  marker.hidden = isolated || (memoryOnly && current.variant === 'host') || !visible(current) || x < 75 || x > canvas.clientWidth - 75 ||
    y < 130 || y > canvas.clientHeight - 106
  marker.style.left = x + 'px'
  marker.style.top = y + 'px'
  const height = current.bounds.getSize(new THREE.Vector3()).y
  marker.style.setProperty('--length', Math.min(y - 111, 130, 35 + zoom * height / 2) + 'px')
}
function render() {
  if (!renderer) return
  const halfWidth = canvas.clientWidth / (2 * zoom)
  const halfHeight = canvas.clientHeight / (2 * zoom)
  camera.left = -halfWidth
  camera.right = halfWidth
  camera.top = halfHeight
  camera.bottom = -halfHeight
  camera.updateProjectionMatrix()
  orient()
  markSelection()
  renderer.render(scene,camera)
}
function resize() {
  renderer?.setSize(canvas.clientWidth, canvas.clientHeight, false)
  fit()
  render()
}
function magnify(factor) {
  zoom = THREE.MathUtils.clamp(zoom * factor, 2, 3000)
  render()
}
function move(dx,dy,pan) {
  if (pan) {
    target.add(new THREE.Vector3(-dx/zoom,dy/zoom,0).applyQuaternion(camera.quaternion))
  } else {
    yaw -= dx*.009
    pitch = THREE.MathUtils.clamp(pitch + dy*.009,-1.55,1.55)
  }
  render()
}
function pick(event) {
  const rect = canvas.getBoundingClientRect()
  pointer.set((event.clientX - rect.left)/rect.width*2-1, 1-(event.clientY-rect.top)/rect.height*2)
  ray.setFromCamera(pointer,camera)
  const groups = parts.filter(visible).map(part => part.group)
  const hits = ray.intersectObjects(groups, true)
  const hit = xray && hits.find(item => item.object.userData.part === current)
  return (hit || hits[0])?.object.userData.part
}
const pointers = new Map()
let start
function distance() {
  const [a,b] = pointers.values()
  return Math.hypot(a.clientX-b.clientX,a.clientY-b.clientY)
}
canvas.onpointerdown = event => {
  tooltip.hidden = true
  canvas.setPointerCapture(event.pointerId)
  pointers.set(event.pointerId,event)
  start = pointers.size === 1 && event.button === 0 ? event : null
}
canvas.onpointermove = event => {
  const previous = pointers.get(event.pointerId)
  if (!previous) {
    const part = pick(event)
    tooltip.hidden = !part
    if (part) {
      tooltip.textContent = part.name
      tooltip.style.left = Math.min(event.offsetX+12,canvas.clientWidth-150) + 'px'
      tooltip.style.top = event.offsetY+14 + 'px'
    }
    return
  }
  const before = pointers.size === 2 ? distance() : 0
  pointers.set(event.pointerId,event)
  if (before) return magnify(distance()/before)
  if (start && Math.hypot(start.clientX-event.clientX,start.clientY-event.clientY) > 4) start = null
  move(event.clientX-previous.clientX,event.clientY-previous.clientY,event.buttons !== 1 || event.shiftKey)
}
canvas.onpointerleave = () => tooltip.hidden = true
canvas.onpointercancel = event => { pointers.delete(event.pointerId); start = null }
canvas.onpointerup = event => {
  pointers.delete(event.pointerId)
  if (start) {
    const part = pick(event)
    if (part) select(part)
  }
  start = null
}
canvas.ondblclick = event => {
  const part = pick(event)
  if (!part) return
  if (opened) {
    isolated = true
    select(part)
  } else {
    enterAssembly(part)
  }
}
canvas.oncontextmenu = event => event.preventDefault()
canvas.onwheel = event => {
  event.preventDefault()
  magnify(Math.exp(-event.deltaY * .0014))
}
canvas.onkeydown = event => {
  const arrows = { ArrowUp:[0,-12], ArrowDown:[0,12], ArrowLeft:[-12,0], ArrowRight:[12,0] }
  if (event.key in arrows) move(...arrows[event.key],event.shiftKey)
  else if (event.key === '+' || event.key === '=') magnify(1.2)
  else if (event.key === '-') magnify(1/1.2)
  else return
  event.preventDefault()
}
byId('help').onclick = () => document.querySelector('dialog').showModal()
byId('plus').onclick = () => magnify(1.25)
byId('minus').onclick = () => magnify(.8)
byId('home').onclick = () => { yaw = -.74; pitch = .47; resize() }
byId('focusPart').onclick = () => {
  switchView('model')
  hidden.delete(current)
  update(false)
  fit(current)
  render()
}
byId('xray').onclick = () => { xray = !xray; update(false) }
byId('research').onclick = () => { research = !research; update(false) }
byId('restore').onclick = () => { switchView('model'); hidden.clear(); memoryOnly = isolated = false; update(true) }
byId('isolate').onclick = () => {
  switchView('model')
  isolated = !isolated
  update(true)
}
byId('removePart').onclick = () => {
  switchView('model')
  isolated = false
  hidden.delete(current)
  if (current.variant === 'host') memoryOnly = false
  if (detached.has(current)) detached.delete(current)
  else detached.add(current)
  update(true)
}
let animation
function transition(end) {
  cancelAnimationFrame(animation)
  const from = spread
  const began = performance.now()
  const reduced = matchMedia('(prefers-reduced-motion: reduce)').matches
  function frame(time) {
    const t = reduced ? 1 : Math.min(1,(time-began)/550)
    spread = from + (end-from) * t*t*(3-2*t)
    place()
    fit()
    render()
    if (t < 1) animation = requestAnimationFrame(frame)
  }
  animation = requestAnimationFrame(frame)
}
byId('assemble').onclick = () => {
  hidden.clear()
  detached.clear()
  memoryOnly = isolated = xray = false
  update(true)
  transition(0)
}
byId('explode').onclick = () => {
  isolated = false
  update(true)
  transition(1)
}
byId('spread').oninput = event => {
  cancelAnimationFrame(animation)
  isolated = false
  spread = Number(event.target.value)/100
  update(true)
}
for (const item of assemblies.flatMap(parent => parent.components)) {
  for (const mesh of item.meshes) {
    mesh.userData.original = mesh.material
    mesh.userData.study = item.study
  }
}
drawSamplingGrid()
drawTree()
drawGraph()
drawCoverage()
drawReview()
inspect()
update(true)
new ResizeObserver(resize).observe(canvas)
