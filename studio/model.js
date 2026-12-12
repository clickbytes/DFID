// Coordinates are illustrative. +X runs from the aperture towards the electronics.
function buildInstrument(scene) {
  const parts = []
  let group, assembly
  function part(section, id, offset) {
    const spec = catalog[id]
    group = new THREE.Group()
    group.name = spec.name
    scene.add(group)
    assembly = { id, section, offset: new THREE.Vector3(...offset), study: 'design', ...spec, group, components: [] }
    parts.push(assembly)
  }

  function component(key, name, role, study = 'design') {
    group = new THREE.Group()
    group.name = name
    assembly.group.add(group)
    assembly.components.push({
      id: assembly.id + '.' + key, section: assembly.name, code: assembly.code,
      group, name, role, study, parent: assembly
    })
  }

  const metal = (color, shine = 55) => new THREE.MeshPhongMaterial({
    color, specular: 0x647180, shininess: shine, side: THREE.DoubleSide
  })
  const silver = metal(0xb9c6d3)
  const white = metal(0xe4edf5)
  const steel = metal(0x536478)
  const black = metal(0x172230, 26)
  const brass = metal(0xd78837)
  const board = metal(0x09636a)
  const light = new THREE.MeshBasicMaterial({ color: 0x61f5ff })
  const glass = metal(0x1467a0, 100)
  // Reflected studio strips give the optical surfaces a changing highlight on rotation.
  if (typeof document !== 'undefined') {
    const cards = Array.from({ length: 6 }, (_, index) => {
      const card = document.createElement('canvas')
      card.width = card.height = 256
      const ctx = card.getContext('2d')
      const gradient = ctx.createLinearGradient(0, 0, index % 2 ? 80 : -80, 256)
      for (const [stop, color] of [[0,'#06162b'],[.32,'#235091'],[.46,'#96edff'],[.5,'#245ead'],[.8,'#0c2549'],[1,'#193560']]) {
        gradient.addColorStop(stop, color)
      }
      ctx.fillStyle = gradient
      ctx.fillRect(0, 0, 256, 256)
      return card
    })
    glass.envMap = new THREE.CubeTexture(cards)
    glass.envMap.colorSpace = THREE.SRGBColorSpace
    glass.envMap.needsUpdate = true
    glass.combine = THREE.MixOperation
    glass.reflectivity = .84
  }

  const cube = new THREE.BoxGeometry()
  const cylinder = new THREE.CylinderGeometry(1, 1, 1, 64)
  function mesh(geometry, material, x, y = 0, z = 0) {
    const object = new THREE.Mesh(geometry, material)
    object.position.set(x, y, z)
    group.add(object)
    return object
  }
  function box(material, x, y, z, width, height, depth) {
    const object = mesh(cube, material, x, y, z)
    object.scale.set(width, height, depth)
    return object
  }
  function disc(material, x, radius, length, y = 0, z = 0) {
    const object = mesh(cylinder, material, x, y, z)
    object.rotation.z = Math.PI / 2
    object.scale.set(radius, length, radius)
  }
  function sleeve(material, x, radius, length, thickness, arc = Math.PI * 2) {
    const inner = radius - thickness
    const points = [[inner,-1],[radius,-1],[radius,1],[inner,1],[inner,-1]]
      .map(([r, sign]) => new THREE.Vector2(r, sign * length / 2))
    const shell = new THREE.LatheGeometry(points, 80, Math.PI / 2 - arc / 2, arc)
    mesh(shell, material, x).rotation.z = Math.PI / 2
  }
  function around(count, radius, callback) {
    for (let i = 0; i < count; i++) {
      const angle = 2 * Math.PI * i / count
      callback(radius * Math.cos(angle), radius * Math.sin(angle), angle)
    }
  }
  function strut(from, to, radius, material) {
    const a = new THREE.Vector3(...from)
    const b = new THREE.Vector3(...to)
    const object = mesh(cylinder, material, ...a.clone().lerp(b, .5).toArray())
    object.scale.set(radius, a.distanceTo(b), radius)
    object.quaternion.setFromUnitVectors(new THREE.Vector3(0, 1, 0), b.sub(a).normalize())
  }
  function chip(x, y, z, size) {
    box(brass, x, y, z, .065, size, size)
    box(black, x - .04, y, z, .08, size * .85, size * .85)
  }

  part('Structure', 'hood', [-4.6,0,0])
  component('tube', 'Hood barrel', 'Carries the aperture rings and shields the entrance pupil.')
  sleeve(silver, -3.2, 1.57, .76, .07)
  component('liner', 'Absorbing liner', 'Limits reflections from the barrel wall. Surface absorption is unspecified.')
  sleeve(black, -3.2, 1.5, .76, .05)
  component('rim', 'End rings', 'Locate both ends of the barrel against the front truss ring.')
  for (const x of [-3.61,-2.8]) sleeve(steel, x, 1.61, .095, .18)
  sleeve(brass, -3.48, 1.59, .08, .04)
  component('fasteners', 'Rim fasteners', 'Indicate the detachable front rim joint. Thread and torque are open.')
  around(16, 1.52, (y,z) => disc(white, -3.665, .029, .028, y, z))
  component('stops', 'Baffle stack', 'Intercepts stray light. Clearances require a field-dependent ray trace.')
  for (let i = 0; i < 6; i++) sleeve(black, -3.5 + i * .12, 1.46, .025, .06)

  part('Structure', 'shell', [-1,3.8,0])
  component('panel', 'Cover panel', 'Shields the upper arc of the truss while leaving service access.')
  sleeve(white, -1.25, 1.65, 2.92, .055, 1.38)
  component('ribs', 'Stiffening ribs', 'Mark possible support stations along the curved cover.')
  for (const x of [-2.64,-1.28,.14]) sleeve(steel, x, 1.695, .09, .11, 1.38)
  component('vents', 'Vent strips', 'Indicate a possible air path. The panel has no modeled cutouts.')
  for (let i = 0; i < 10; i++) box(steel, -2.35 + i * .087, 1.646, 0, .046,.02,.36)

  part('Structure', 'truss', [-1,0,0])
  component('rings', 'End frames', 'Maintain the separation of the two mirror supports.')
  for (const x of [-2.64,.13]) {
    sleeve(steel, x, 1.58, .18, .16)
    sleeve(brass, x, 1.59, .046, .025)
  }
  component('braces', 'Axial and diagonal braces', 'Tie the end frames together and resist relative rotation.')
  around(8, 1.49, (y,z,angle) => {
    disc(black, -1.25,.055,2.77,y,z)
    const next = angle + Math.PI / 4
    strut([-2.6,y,z], [.12,1.49*Math.cos(next),1.49*Math.sin(next)], .04, silver)
    for (const x of [-2.46,-.05]) disc(brass,x,.081,.2,y,z)
  })
  component('rail', 'Mount rail', 'Connects the tube to a future pointing mount.')
  box(steel,-1.2,-1.58,0,3.25,.16,.68)
  box(black,-1.2,-1.72,0,3.42,.12,.87)

  part('Optical head', 'secondary', [-3.2,0,0])
  component('cell', 'Secondary cell', 'Holds the central reflector at the spider hub.')
  disc(black,-2.59,.38,.32)
  component('surface', 'Reflecting surface', 'Returns the incident beam toward the central bore.')
  disc(glass,-2.41,.33,.06)
  component('cap', 'Alignment cap', 'Represents the rear surface where collimation adjustments would attach.')
  disc(steel,-2.78,.32,.07)
  disc(brass,-2.83,.15,.035)
  component('spider', 'Support spider', 'Positions the secondary and introduces pupil obstruction.')
  around(4,.86,(y,z,a) => { box(steel,-2.6,y,z,.115,1.16,.045).rotation.x = a })

  part('Optical head', 'primary', [.05,0,0])
  component('cell', 'Primary cell', 'Supports the primary mirror around the returning beam.')
  sleeve(steel,.36,1.56,.26,1.28)
  sleeve(black,.23,1.55,.09,.13)
  component('surface', 'Concave surface', 'Focuses collected light toward the secondary. The surface is illustrative.')
  const profile = Array.from({length: 21}, (_,i) => {
    const radius = .28 + i * .057
    return new THREE.Vector2(radius, -.218 + radius * radius * .061)
  })
  mesh(new THREE.LatheGeometry(profile, 96), glass, 0).rotation.z = Math.PI / 2
  component('bore', 'Central collar', 'Defines the return aperture into the rear optics.')
  sleeve(brass,.22,.33,.16,.05)
  component('retainers', 'Retaining hardware', 'Marks the interface between mirror cell and end frame.')
  around(20,1.49,(y,z) => disc(silver,.179,.028,.05,y,z))

  part('Optical head', 'guide', [-1,0,2.6])
  component('bracket', 'Guide bracket', 'Connects the auxiliary sightline to the truss.')
  box(steel,-.83,0,1.61,.64,.27,.25)
  component('tube', 'Guide barrel', 'Holds the guide objective and rear imaging plane.')
  disc(white,-.9,.256,1.3,0,1.92)
  for (const x of [-1.52,-.96,-.3]) disc(black,x,.28,.1,0,1.92)
  component('objective', 'Guide objective', 'Collects guide light to estimate angular drift.')
  disc(glass,-1.58,.22,.04,0,1.92)
  disc(brass,-1.42,.267,.06,0,1.92)

  part('Acquisition', 'relay', [.98,0,0])
  component('barrel', 'Relay barrel', 'Locates the field optics behind the primary mirror.')
  disc(steel,.77,.53,.52)
  component('lens', 'Relay optic', 'Relays the field image. S04 approximates blur with a kernel, without tracing lens surfaces.', 'S04')
  disc(glass,.49,.42,.045)
  component('spacers', 'Lens spacers', 'Indicate axial seating points for relay optics.')
  for (const x of [.56,.89,1]) sleeve(brass,x,.57,.07,.07)

  part('Acquisition', 'sampler', [1.9,0,0])
  component('carrier', 'Sampler mount', 'Registers the array against the foreoptics.')
  box(steel,1.19,0,0,.3,1.34,1.34)
  component('lenslets', 'Lenslet array', 'Divides the field into spatial samples. S04 models binning at the detector only.', 'S04')
  for (let i = -3; i <= 3; i++) {
    for (let j = -3; j <= 3; j++) box(glass,1.026,i*.15,j*.15,.04,.14,.14)
  }
  component('edge', 'Edge supports', 'Mark the mechanical interface along the sampler edge.')
  for (let i = 0; i < 9; i++) box(black,1.19,-.48 + i*.12,.68,.24,.061,.05)

  part('Acquisition', 'grating', [2.55,0,0])
  component('carrier', 'Disperser mount', 'Holds the dispersive plate at its selected angle.')
  box(steel,1.435,0,0,.08,1.26,1.26)
  component('plate', 'Grating substrate', 'Provides a flat optical surface for the illustrative groove pattern.')
  box(glass,1.38,0,0,.03,1.1,1.1)
  component('grooves', 'Groove pattern', 'Represents wavelength dispersion. The spectral analysis uses channel edges rather than a physical groove prescription.', 'spectral')
  for (let i = 0; i < 26; i++) box(silver,1.36,0,-.5+i*.04,.009,1.06,.009)
  component('retainers', 'Plate retainers', 'Locate the substrate inside the disperser mount.')
  for (const y of [-.59,.59]) box(brass,1.385,y,0,.06,.07,1.24)

  part('Acquisition', 'lamp', [1.9,2.25,0])
  component('support', 'Source mount', 'Indicates the support beside the integral-field unit.')
  box(steel,1.3,.81,0,.34,.32,.34)
  component('body', 'Lamp body', 'Encloses a proposed source of reference lines.')
  disc(brass,1.33,.24,.63,1.14)
  component('window', 'Reference output', 'Would supply lines for the wavelength solution. The drift forecast studies differential shifts.', 'drift')
  disc(light,.99,.185,.07,1.14)
  component('cap', 'Lamp end cap', 'Marks the proposed electrical interface for the source.')
  disc(black,1.66,.25,.15,1.14)

  part('Acquisition', 'detector', [3.15,0,0])
  component('plate', 'Detector backplate', 'Supports the sensor package and couples it to the cooling interface.')
  box(steel,1.74,0,0,.18,1.74,1.74)
  component('seat', 'Sensor carrier', 'Holds the active area in the focal plane.')
  box(brass,1.61,0,0,.09,1.47,1.47)
  box(black,1.552,0,0,.055,1.29,1.29)
  component('pixels', 'Photosensitive tiles', 'C3 varies angular sampling at fixed field budget. The grid depicts synthetic samples across the field.', 'C3')
  box(metal(0xffffff),1.517,0,0,.03,1.17,1.17)
  component('fasteners', 'Corner retainers', 'Represent four mounting positions at the package corners.')
  for (const y of [-.79,.79]) for (const z of [-.79,.79]) disc(white,1.64,.046,.06,y,z)
  component('cooler', 'Heat sink', 'Carries heat away from the backplate. Thermal resistance is open.')
  for (let i = 0; i < 16; i++) box(silver,1.92,0,-.75+i*.1,.18,1.52,.045)

  part('Acquisition', 'readout', [4.1,0,0])
  component('board', 'Readout PCB', 'Carries the control package and frame interfaces.')
  box(board,2.16,0,0,.07,1.62,1.62)
  component('controller', 'Readout controller', 'S04 generates raw counts, gain corrections and missing samples. The controller package is conceptual.', 'S04')
  chip(2.1,0,0,.65)
  component('channels', 'Channel packages', 'Physical channel count affects read noise. The spectral calculation compares alternative channel layouts.', 'spectral')
  for (const side of [-.59,.59]) {
    for (let i = -2; i <= 2; i++) chip(2.1,side,i*.28,.2)
    box(brass,2.1,0,side,.12,.84,.105)
  }
  component('indicators', 'Status indicators', 'Mark the service edge of the readout board.')
  for (let i = 0; i < 5; i++) disc(light,2.1,.032,.08,-.28+i*.14,.735)

  part('Compute station', 'cpu', [5.4,0,0])
  component('board', 'Host PCB', 'Carries the processor, memory sockets and peripheral connections.')
  box(board,3.45,0,0,.1,1.97,1.97)
  component('processor', 'Processor package', 'M06 checks sequential projection timing for the captured CPU and runtime.', 'M06')
  chip(3.35,0,0,1.18)
  component('cooler', 'CPU heat sink', 'Distributes heat from the processor. Fin count is illustrative.')
  for (let i = 0; i < 15; i++) box(silver,3.16,0,-.55+i*.079,.26,1.09,.044)
  component('sockets', 'Memory sockets', 'Indicate the interface to the removable memory carrier.')
  for (const y of [-.8,.8]) box(black,3.385,y,0,.06,.22,1.79)
  component('aux', 'Peripheral packages', 'Illustrate supporting board logic with unspecified interfaces.')
  for (let i = 0; i < 6; i++) chip(3.34,-.53+i*.21,.82,.16)

  part('Compute station', 'ram', [5.4,2.7,0])
  for (let i = 0; i < 3; i++) {
    component('module-' + (i + 1), 'Module ' + (i + 1),
      'A1 compares CPU access layouts across host arrays. It does not measure individual modules.', 'A1')
    const x = 3.08 + i*.12
    box(board,x,.8,0,.032,.318,1.65)
    for (let j = 0; j < 8; j++) box(black,x-.035,.8,-.7+j*.2,.04,.21,.156)
    box(brass,x,.64,0,.04,.04,1.61)
  }
  // Optional conceptual layout in the same envelope as the host memory.
  part('Compute station', 'banks', [5.4,2.7,0])
  component('board', 'Bank PCB', 'Carries the two example bank groups and their proposed local logic.')
  const carrier = metal(0x243b62)
  box(carrier,3.31,.8,0,.05,.38,1.84)
  component('edge', 'Host contacts', 'Mark the edge interface. M07 accounts for logical link traffic.', 'M07')
  for (let pin = 0; pin < 54; pin++) {
    if (pin !== 22) box(brass,3.277,.633,-.875 + pin*.033,.016,.045,.023)
  }
  for (const side of [-1,1]) {
    component(side < 0 ? 'bank-a' : 'bank-b', side < 0 ? 'Bank A' : 'Bank B',
      'The placement model assigns tiles to banks and checks working capacity per tile.', 'M07')
    for (let i = 0; i < 4; i++) {
      const z = side * (.4 + i*.14)
      box(black,3.24,.816,z,.09,.24,.117)
      box(steel,3.19,.816,z,.015,.19,.085)
      box(brass,3.278,.66,z,.02,.07,.027)
      box(brass,3.281,.952+i*.009,z/2,.008,.004,Math.abs(z))
      box(brass,3.281,.94+i*.0045,z,.008,.024+i*.009,.005)
      disc(silver,3.18,.009,.006,.74,z)
    }
    for (let i = 0; i < 6; i++) box(silver,3.272,.711+i*.04,side*.305,.024,.016,.042)
    disc(brass,3.276,.025,.02,.948,side*.88)
    disc(black,3.263,.014,.01,.948,side*.88)
  }

  part('Compute station', 'engines', [4.1,3.4,0])
  for (const side of [-1,1]) {
    component(side < 0 ? 'lane-a' : 'lane-b', side < 0 ? 'Local lane A' : 'Local lane B',
      'M07 charges one virtual lane per bank and reserves it through commit.', 'M07')
    box(carrier,3.155,.8,side*.6,.04,.32,.61)
    chip(3.1,.8,side*.6,.28)
    box(brass,3.006,.8,side*.6,.04,.17,.17)
    for (const offset of [-.21,.21]) {
      for (let j = 0; j < 5; j++) box(silver,3.12,.7+j*.05,side*.6+offset,.05,.019,.106)
    }
  }

  part('Compute station', 'control', [2.8,4,0])
  component('base', 'Control substrate', 'Connects the proposed shared sequencer to the local lanes.')
  box(carrier,3.19,.8,0,.18,.33,.52)
  component('sequencer', 'Program sequencer', 'M07 charges dispatch cost. Microcode execution remains a proposal.', 'M07')
  chip(3.06,.8,0,.275)
  component('signals', 'Control traces', 'Show a possible route for commands and completion events.')
  for (const side of [-1,1]) {
    for (let j = 0; j < 4; j++) box(light,3.09,.725+j*.05,side*.21,.025,.014,.12)
  }

  part('Compute station', 'rack', [6.8,0,0])
  component('back', 'Rack backplane', 'Closes the rear of the off-instrument station.')
  box(steel,3.98,0,0,.12,2.25,2.25)
  for (const side of [-1.065,1.065]) {
    component(side < 0 ? 'lower' : 'upper', side < 0 ? 'Lower tray' : 'Upper tray',
      'Supports the host assembly and indicates the removable chassis edge.')
    box(brass,2.91,side,0,.08,.115,2.25)
    box(silver,3.424,side,0,1.14,.097,2.22)
    component(side < 0 ? 'left' : 'right', side < 0 ? 'Left wall' : 'Right wall',
      'Marks a ventilated side of the chassis. Vent markings do not encode measured airflow.')
    box(steel,3.424,0,side,1.14,2.063,.1)
    for (let i = 0; i < 11; i++) box(black,3.04+i*.076,0,side*1.05,.038,1.55,.022)
  }
  for (const parent of parts) {
    parent.meshes = []
    for (const item of parent.components) {
      item.meshes = item.group.children
      parent.meshes.push(...item.meshes)
    }
    for (const item of [parent, ...parent.components]) {
      item.bounds = new THREE.Box3().setFromObject(item.group)
      item.center = item.bounds.getCenter(new THREE.Vector3())
    }
    // Keep front-to-back order while spreading the pieces along the instrument axis.
    const ordered = [...parent.components].sort((a, b) => a.center.x - b.center.x)
    const spacing = parent.bounds.getSize(new THREE.Vector3()).length() * .52
    for (const [index, item] of ordered.entries()) {
      const slot = index - (ordered.length - 1) / 2
      item.offset = new THREE.Vector3(slot * spacing, 0, 0)
    }
  }
  return parts
}
