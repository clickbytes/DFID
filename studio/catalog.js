// The part IDs also identify nodes in the functional graph and design review.
const catalog = {
  hood: {
    name: 'Aperture hood', code: 'Frame',
    role: 'The entrance cylinder and internal baffles limit stray light before it reaches the primary mirror. The front rim defines the opening shown here.',
    check: 'The rings have arbitrary clearances. An off-axis beam could clip a baffle and reduce the usable field.',
    next: 'Trace central and edge rays through the opening, then size the stops and specify the internal finish.'
  },
  shell: {
    name: 'Upper shell', code: 'Frame',
    role: 'A removable panel covers the upper truss. Its ribs suggest attachment points and the slots illustrate a possible ventilation path.',
    check: 'The panel covers only an arc. The raised seams and slots are surface details with no latches, seals or air path.',
    next: 'Define service access, fasteners, light traps and clearance around the guide camera before closing the sides.'
  },
  truss: {
    name: 'Optical truss', code: 'Frame',
    role: 'The two end rings and diagonal braces hold the mirror cells apart. The lower rail represents the interface to a pointing mount.',
    check: 'The drawing fixes mirror spacing in all orientations. It omits the mount, alignment adjustments, joint compliance and thermal expansion.',
    next: 'Locate the support points, estimate flexure over the pointing range and assign a collimation tolerance.'
  },
  secondary: {
    name: 'Secondary mirror', code: 'O1',
    role: 'The spider supports the central reflector. It returns light from the primary through the primary’s opening and into the rear optics.',
    check: 'A flat disc stands in for the secondary. The central obstruction and spider affect the point spread function.',
    next: 'Specify the surface prescription, mirror spacing and adjustment range. Check beam clearance through the primary.'
  },
  primary: {
    name: 'Primary mirror', code: 'O1',
    role: 'The concave annulus collects incoming light and directs it toward the secondary. A central opening passes the returning beam.',
    check: 'The rendered curvature and bore are illustrative. The example 2 m aperture and 20 m focal length describe a possible system, not the mesh scale.',
    next: 'Choose a passband, coating and figure error budget. Evaluate both mirrors together with atmospheric seeing.'
  },
  guide: {
    name: 'Guide camera', code: 'O2',
    role: 'This side telescope tracks a guide source. Time-tagged image positions let a pointing controller estimate drift during an exposure.',
    check: 'The tube has an independent sightline. Relative motion between the guide and science optics can mimic pointing drift.',
    next: 'Model a common alignment reference, exposure clock, mount feedback and field-dependent registration error.'
  },
  relay: {
    name: 'Foreoptics', code: 'O3',
    role: 'The relay accepts the returning beam, selects a field and forms an image at the integral-field sampler. Its magnification sets the angular sampling.',
    check: 'The barrel hides the field stop and relay. The straight layout compresses the folded optical bench into a single axis.',
    next: 'Lay out the fold mirrors, aperture stop and reference injection point. Budget throughput and image quality across the field.'
  },
  sampler: {
    name: 'Field sampler', code: 'O4',
    role: 'An illustrative lenslet array divides the angular image into spatial samples. Each sample feeds a spectrum in the dispersive stage.',
    check: 'The 7 × 7 face is a visual shorthand. Angular samples and wavelength bins alone cannot locate a source along the line of sight.',
    next: 'Compare lenslets, image slicers and fibres. Map each sample to a detector trace and check for spectral overlap.'
  },
  grating: {
    name: 'Disperser', code: 'O4',
    role: 'A grating separates the wavelengths carried by each spatial sample. Camera optics would focus the dispersed light onto the detector.',
    check: 'The plate and grooves identify the dispersive stage. Their pitch, angle and spacing have no optical calibration.',
    next: 'Specify a collimator, diffraction order, spectral range, camera and line spread function. Check trace spacing at the detector.'
  },
  lamp: {
    name: 'Reference lamp', code: 'O5',
    role: 'A reference source supplies identifiable spectral lines. Comparing their measured positions across exposures constrains the wavelength solution.',
    check: 'The lamp floats above the sampler without a coupling path. A wavelength reference alone leaves absolute flux, pixel gain and dark current unresolved.',
    next: 'Add a selectable injection path, flat-field source, dark shutter and calibration records linked to each frame.'
  },
  detector: {
    name: 'Detector array', code: 'O6', study: 'C3',
    role: 'Pixels integrate charge from the dispersed light. Readout converts it to counts with exposure timing, detector coordinates and calibration identifiers.',
    check: 'The grid shows the selected C3 sampling density. Pixel pitch, quantum efficiency, saturation and cooling remain open.',
    next: 'Match the pitch to the optical image and line spread. Specify the read noise, full well, masks and thermal interface.'
  },
  readout: {
    name: 'Readout board', code: 'O7', study: 'S04',
    role: 'The illustrated controller buffers detector samples, timestamps frames and attaches quality flags. Corrections belong in a derived stream so the original counts remain available.',
    check: 'S04 exercises synthetic detector effects. The board lacks a clock source, converters, queue limits and a defined host link.',
    next: 'Draw the readout channels and host connection. Test burst arrivals, dropped samples and recovery against frame identifiers.'
  },
  cpu: {
    name: 'CPU module', code: 'O8', study: 'M06',
    role: 'The host coordinates calibration, provenance and numerical work. A finned heat sink covers the processor. The classical reference includes CPU and optional GPU offload.',
    check: 'M06 covers one sequential CPU projection on one host. The rendering omits the GPU, device memory and transfers.',
    next: 'Add the accelerator and interconnect once a topology is selected. Compare matched outputs and charge upload, execution and return traffic.'
  },
  ram: {
    name: 'Memory bank', code: 'O8', study: 'A1', variant: 'host',
    role: 'The three illustrative modules hold arrays used by the CPU. Array layout and traversal order determine which addresses follow one another during projection.',
    check: 'A1 varies host code and layout. Its failed array-of-structures column screen concerns timing prediction. Module count, capacity and physical bank mapping remain unspecified.',
    next: 'Add socket and channel topology. Measure cache traffic and address strides separately before attributing the timing residual to a device.'
  },
  banks: {
    name: 'Bank carrier', code: 'O8 · A', study: 'M07', variant: 'local',
    role: 'The two package groups represent the two modeled banks. Each bank shares local resources across many logical blocks. Gold tracks mark the proposed data interface.',
    check: 'The bank working budget covers one tile and its descriptors. It excludes persistent data, code and error correction. Package sizes and counts are illustrative.',
    next: 'Map blocks to banks, reserve storage overhead and test capacity fallback with the same numerical workload on the host.'
  },
  engines: {
    name: 'Near-bank engines', code: 'O8 · A', study: 'M07', variant: 'local',
    role: 'Two copper packages illustrate shared engines next to the banks. A proposed engine could update a dirty mask or accumulate a bounded local residual.',
    check: 'M07 accounts for local work and traffic. It runs no microcode. Global covariance and nonlocal solves still need coordinated compute.',
    next: 'Define authorized reads, bounded staging and deterministic reductions. Compare committed outputs against a CPU reference, including retries.'
  },
  control: {
    name: 'Microcode controller', code: 'O8 · A', study: 'M07', variant: 'local',
    role: 'The center package represents a sequencer and program store. A descriptor would identify the program, block owner, version, permitted dependencies and work budget.',
    check: 'The cyan traces illustrate control links. No physical board or instruction set has been selected. The placement study only charges dispatch and resource costs.',
    next: 'Specify version checks, queue backpressure and atomic commit of derived results. Route rejected work to the CPU and keep RAW immutable.'
  },
  rack: {
    name: 'Rack enclosure', code: 'O8',
    role: 'The external chassis houses the host and memory. The open front exposes replaceable electronics. Side vents mark a possible cooling path.',
    check: 'The rack sits beside the detector for inspection. Power, cooling, archival storage and the cable from the instrument are absent.',
    next: 'Separate the station from the optical bench, budget link and storage load, and define airflow and maintenance access.'
  }
}

const reviewTopics = [
  ['Assembly and scale', 'The exploded layout uses display offsets. Detached parts move to a staging row without checking collisions.', 'Define reference planes, mating surfaces, tolerances and removal order. Check fit before using the model for fabrication.'],
  ['Signal and calibration', 'The graph shows intended transfers. The model has no end-to-end optical or electronic response.', 'Connect throughput, stray light, line response, noise and calibration uncertainty to a shared exposure and frame ID.'],
  ['Data integrity', 'The concept calls for immutable RAW, versioned calibration and traceable derived products. Storage and recovery are absent from the mesh.', 'Show the archive, checksums, timestamps, version ledger and handling of missing samples. Preserve unknown values separately from zero.'],
  ['Research scope', 'Study colors describe related evidence. They cannot establish readiness of a component. S03 studies depth ambiguity and C6 studies a synthetic forecast.', 'Track implementation, evidence class, study decision and provenance independently. Keep the two studies on the data path.'],
  ['Memory comparison', 'A1 measures host kernels. M07 uses virtual bank budgets. Neither result qualifies a physical microcode engine.', 'Require equal numerical quality, calibrated memory and link costs, traffic, energy and recovery measurements before ranking hardware.'],
  ['Model maintenance', 'Live mode reads a fixed set of local result files. New protocols and changed schemas require a mapping. The offline snapshot can age.', 'Version the mappings, check source hashes and record a snapshot revision. Verify links and interaction on narrow screens after model changes.']
]
