const offlineData = {
  "design": {
    "kind": "Concept",
    "title": "Design basis",
    "scope": "Illustrative geometry. No simulator mapping for this item.",
    "report": "docs/ARCHITECTURE.md",
    "hashes": {
      "docs/ARCHITECTURE.md": "b432e729e1bd34ce28317ed5ecc4365fdb9f0097a820a83b29dc2310a4493b59"
    },
    "errors": [],
    "rows": []
  },
  "drift": {
    "kind": "Analysis",
    "title": "Wavelength calibration",
    "scope": "The F010 count model forecasts false alarms under differential shifts. Lamp hardware remains open.",
    "report": "docs/SPECTRAL-PAIR-FORECAST.md",
    "finding": "F010",
    "hashes": {
      "docs/SPECTRAL-PAIR-FORECAST.md": "84a131b575bf5121b97bbd5c1a95146318288d72c0fb84c51763ab41a79229e8",
      "FINDINGS.md": "2091fc13c099ee9fcb1863359cc58789fba6f11d5e403de035d41acced87c32c"
    },
    "errors": [],
    "rows": []
  },
  "spectral": {
    "kind": "Analysis",
    "title": "Spectral channels",
    "scope": "F013 compares channel counts at fixed throughput under read noise. This calculation leaves the grating and readout hardware open.",
    "report": "docs/SPECTRAL-READOUT-INFORMATION.md",
    "finding": "F013",
    "hashes": {
      "docs/SPECTRAL-READOUT-INFORMATION.md": "4c224fdc94688d307a40eea64265867279b1042ea2035a94c94616c2a8195a88",
      "FINDINGS.md": "8817b664dd5fa9295dd64fa1bbefd70fa0c384a53f099a3422ce2e2d25b017f3"
    },
    "errors": [],
    "rows": []
  },
  "S04": {
    "kind": "Synthetic",
    "title": "Detector controls",
    "scope": "Development controls on synthetic sheets. Gain is known and paired images share noise. Each row is a detector-response check.",
    "report": "docs/INSTRUMENT.md",
    "code": [
      "sim/src/Simulation/InstrumentResponse.cs",
      "sim/src/Application/InstrumentStudy.cs"
    ],
    "test": "sim/tests/instrument.py",
    "protocol": "sim/protocols/s04.json",
    "result": "sim/evidence/2026-12-12/report.json",
    "hashes": {
      "docs/INSTRUMENT.md": "54894808e1ca248408cadb0dad8586810a44ccc493f7f9411a4a5bddf2cc5c04",
      "sim/src/Simulation/InstrumentResponse.cs": "ea78a105d0101a022bbfbab82a61f312d7c59dfa6383a81533c3e906597f3802",
      "sim/src/Application/InstrumentStudy.cs": "93a1f142b5ae68a12cfd6f75ef7113280e39ff5b00d5077bb3fb02c04b134ed1",
      "sim/protocols/s04.json": "658992d3acd3911170e722b74889c2a4c4d56f81bf2682efeb2d2818c73030bf",
      "sim/tests/instrument.py": "d8b3400dcc32cb9505f25329466fff52c722ef58242d8c8e6f78130428ef32cd",
      "sim/evidence/2026-12-12/report.json": "9be3f7514a7a8083878ef5d2e5ab88275adfdb4a5a64bc092dbecaf4b7aaf7c8"
    },
    "errors": [],
    "rows": [
      [
        "ideal",
        true
      ],
      [
        "psf",
        true
      ],
      [
        "sampling",
        true
      ],
      [
        "poisson",
        true
      ],
      [
        "read",
        true
      ],
      [
        "missing",
        true
      ],
      [
        "drift",
        true
      ],
      [
        "combined",
        true
      ]
    ],
    "passed": true
  },
  "C3": {
    "kind": "Synthetic",
    "title": "Sampling under noise",
    "scope": "Noise SD and mean RMSE gain (16² minus 64²) for four slabs. Negative values favor the coarser detector under this field budget.",
    "report": "docs/NOISE-RESULTS.md",
    "code": [
      "sim/src/Application/NoiseStudy.cs",
      "sim/src/Simulation/NoiseCases.cs"
    ],
    "test": "sim/tests/noise.py",
    "protocol": "docs/NOISE-PROTOCOL.md",
    "result": "sim/evidence/noise-v1/summary.json",
    "finding": "F004",
    "hashes": {
      "docs/NOISE-RESULTS.md": "83b84579a9476a4b5883d5cbedd662e4a1bd2b67cc0b78cf33090f8c5de03c10",
      "sim/src/Application/NoiseStudy.cs": "4318e6cdda9b8a9c5cbf3a9a54e0716a97c9e7a4209474f204a36566990ab8d0",
      "sim/src/Simulation/NoiseCases.cs": "34d06d60a3b456c52b17d17090b07882570a7511b2517ed9e535ea342a8a5787",
      "docs/NOISE-PROTOCOL.md": "d11e429fcdeb798e937e1868e0374fc74824aeb68aa277c8bbeb80b948d1638c",
      "sim/tests/noise.py": "f88cff5a1d0de90218d6f58f81b03c91834c1c163d5dd0e8f01fd42a71edc937",
      "sim/evidence/noise-v1/summary.json": "8a3d8b88e306aebc9c2a469fc55c994e3d5caf7268eaacadde9232fa94ff977e",
      "FINDINGS.md": "e8cac7b1846b495b0a0b8dfd51aab38c02f741cc3946e2a5d3faafb905e3c54d"
    },
    "errors": [],
    "rows": [
      [
        "0",
        0.0019078710748655536
      ],
      [
        "0.005",
        -0.16096128719175673
      ],
      [
        "0.02",
        -0.38550611446571237
      ],
      [
        "0.05",
        -0.4002715249894281
      ]
    ],
    "grids": {
      "16": 0.03699513647513693,
      "32": 0.03842441469127923,
      "64": 0.2001143840812044
    }
  },
  "M06": {
    "kind": "CPU study",
    "title": "Projection timing",
    "scope": "Median absolute percentage error on withheld cube sizes for one sequential CPU kernel.",
    "report": "docs/M06.md",
    "code": [
      "sim/src/Simulation/ProjectionKernel.cs",
      "sim/src/Machine/Calibration.cs",
      "sim/src/Cli/CalibrationCommand.cs"
    ],
    "test": "sim/tests/calibration.py",
    "protocol": "sim/protocols/m06-v1.json",
    "result": "sim/evidence/2026-12-12/calibration.json",
    "hashes": {
      "docs/M06.md": "a36b2b13454b123cf91b52071bf7266c3df32733a44a0da7eee82aa93c1e5b27",
      "sim/src/Simulation/ProjectionKernel.cs": "046baaa1d9e4dfa8ab7985c8d8de066ea83ab6a9ec7154e6c91f4733eed2f733",
      "sim/src/Machine/Calibration.cs": "0d03737a2bd046ee6b4521d47ce91e71ba6eb52054bfff37107ec91da07cc47a",
      "sim/src/Cli/CalibrationCommand.cs": "bea587a925fdd60d03346a400fa6a9637ea50de470f0c6103a3737eb034556f5",
      "sim/protocols/m06-v1.json": "aadb35ca5d26f4dc24d79ea486ee75524547c5bf3bd2220fcd9d8fcd09d65562",
      "sim/tests/calibration.py": "422e45800a31914f0af16b54fd5bf055dc258dd0eba0e907655a09d5252d58e5",
      "sim/evidence/2026-12-12/calibration.json": "ea6122bf2b1490f3526d726c0ded7527648099266002f2d6d9511b7efab1e7e9"
    },
    "errors": [],
    "rows": [
      [
        "48³",
        4.207264240610671
      ],
      [
        "96³",
        9.71643811409004
      ]
    ],
    "passed": true
  },
  "A1": {
    "kind": "CPU study",
    "title": "Memory layout",
    "scope": "Timing prediction screen by layout and traversal order on one CPU host.",
    "report": "docs/MEMORY.md",
    "code": [
      "sim/src/Machine/LayoutBenchmark.cs",
      "sim/src/Machine/ProjectionLayouts.cs"
    ],
    "test": "sim/tests/memory.py",
    "protocol": "sim/protocols/memory-v1.json",
    "result": "sim/evidence/memory-a1/capture.json",
    "hashes": {
      "docs/MEMORY.md": "8e35087d2e0dd6d9d4f513bbbad66e9c632c6d9c0eedce459c2ac6238e34a18e",
      "sim/src/Machine/LayoutBenchmark.cs": "be6c4cad8604cff5838655ed6674bf7e7a746f7aa5572f4b87fbb1f768d24ff6",
      "sim/src/Machine/ProjectionLayouts.cs": "681c1a76983e9e94bc57027f4b68f8dad65b1d6b6e45a73e8fb093820f017d04",
      "sim/protocols/memory-v1.json": "7004e43977cfe5de81003f8ac482eb9b1ed95b3db22d99697fe43be8d59c7490",
      "sim/tests/memory.py": "d85b218bdbf4fb709f5c2294fb3ddbfc7da8d3bbe7ccecf446a9871f5bb3f55b",
      "sim/evidence/memory-a1/capture.json": "05ca5ac3fb2a7fc4434f654a0a8e3b62ab5349bb08c6e6fd94f9e520a69f0066"
    },
    "errors": [],
    "rows": [
      [
        "soa · column",
        true
      ],
      [
        "soa · plane",
        true
      ],
      [
        "soa · blocked",
        true
      ],
      [
        "aos · column",
        false
      ],
      [
        "aos · plane",
        true
      ],
      [
        "aos · blocked",
        true
      ]
    ],
    "passed": false
  },
  "M07": {
    "kind": "Cost model",
    "title": "Near-bank capacity",
    "scope": "Fixed local policy, four slabs. Grid size, tiles returned to CPU and bytes per tile. The mark is the bank limit. Hardware ranking is withheld.",
    "report": "docs/VOLUME-PLACEMENT.md",
    "code": [
      "sim/src/Machine/PlacementStudy.cs",
      "sim/src/Machine/PlacementCost.cs",
      "sim/src/Cli/PlacementExperiment.cs"
    ],
    "test": "sim/tests/volume_placement.py",
    "protocol": "sim/protocols/placement-v1.json",
    "result": "sim/evidence/placement-v1/projection.json",
    "hashes": {
      "docs/VOLUME-PLACEMENT.md": "39dd21c72afddc9f77a7ce3f23c3d30b23513c7ddf23192aa3a5972435ae775d",
      "sim/src/Machine/PlacementStudy.cs": "a2797bb3481a6e02f09daedd8d3bd6056941ae6abed7859826b6bbebd381f525",
      "sim/src/Machine/PlacementCost.cs": "898d0dfddd62b29d1669c6aa96335ae43e09e5666a205326765733bdad97ca94",
      "sim/src/Cli/PlacementExperiment.cs": "dfa7113dbe12a442072307418aebd4d15c1e36137947e60d4d058d71df7c4cad",
      "sim/protocols/placement-v1.json": "6c227701947d53e7dea647ff72dd6af9e349e2938c9f682e52a61730c9f28926",
      "sim/tests/volume_placement.py": "d6a67269d2498fe1f9a9dc3390c5d921e4961a98a8cb6416f43f211e17605354",
      "sim/evidence/placement-v1/projection.json": "f4d3a026e7f13335221c25f1332fd7f65ccb1a88ac0b5d83718dc80b9cc88d57"
    },
    "errors": [],
    "rows": [
      [
        "16³ · 0/16",
        2880
      ],
      [
        "32³ · 0/32",
        10368
      ],
      [
        "64³ · 0/64",
        39168
      ],
      [
        "128³ · 128/128",
        152064
      ]
    ],
    "budget": 65536
  },
  "S03": {
    "kind": "Synthetic",
    "title": "Depth ambiguity",
    "scope": "Mean Brier score by method at the primary noise level. Lower scores indicate better probability estimates.",
    "report": "docs/S03.md",
    "code": [
      "sim/src/Application/ProbeStudy.cs",
      "sim/src/Application/ProbeInference.cs",
      "sim/src/Simulation/GaussianProbe.cs"
    ],
    "test": "sim/tests/science.py",
    "protocol": "sim/protocols/s03-v1.json",
    "result": "sim/evidence/2026-12-12/summary.json",
    "hashes": {
      "docs/S03.md": "799addae099e25382e8f64cb0b97f5e8e18f2e8e38e170a5e465085b10564561",
      "sim/src/Application/ProbeStudy.cs": "e0a659621b8ef7c7d638926d21ab15fd2c8431e0db83bbdeaccff16e997351ff",
      "sim/src/Application/ProbeInference.cs": "7d73f10e4ec955601239242e48030c7952d0065fab6bd92c22b10d7c415a9a92",
      "sim/src/Simulation/GaussianProbe.cs": "157ff6fdf4eec84bddd207533a846de920ae345aa31e244b90a96bbab32e6ea4",
      "sim/protocols/s03-v1.json": "55b6aa22b1a247709c05bc03c12300c31e68fe3a0123d30c4b431b36904f5c09",
      "sim/tests/science.py": "1f0bce8f33d80119308836f71d26ae06f1e1b244a5a65fa28c6234838c11086b",
      "sim/evidence/2026-12-12/summary.json": "915f0bd87c29cefa9bf6d80c78a7fd29be1d43c2edbb3bc444fc86d6079c4bfe"
    },
    "errors": [],
    "rows": [
      [
        "image",
        0.25
      ],
      [
        "probe",
        0.12146097789803671
      ],
      [
        "shuffled",
        0.3810303932798523
      ]
    ],
    "passed": true
  },
  "C6": {
    "kind": "Synthetic",
    "title": "Epoch uncertainty",
    "scope": "Interval coverage under the complete uncertainty model by elapsed time for one synthetic tracer.",
    "report": "docs/EPOCH-UNCERTAINTY-RESULTS.md",
    "code": [
      "sim/src/Application/EpochUncertainty.cs",
      "sim/src/Simulation/EpochCases.cs"
    ],
    "test": "sim/tests/epoch_uncertainty.py",
    "protocol": "docs/EPOCH-UNCERTAINTY-PROTOCOL.md",
    "result": "sim/evidence/epoch-uncertainty-v1/summary.json",
    "finding": "F006",
    "hashes": {
      "docs/EPOCH-UNCERTAINTY-RESULTS.md": "af0f52e840bc02bdc5abc93b1b38310cdb6d7a3c4000ff67f38065afafbfa443",
      "sim/src/Application/EpochUncertainty.cs": "b84631725c6081df521ef540a294f178fec5d6bd9b92ec25dca44559dbe90972",
      "sim/src/Simulation/EpochCases.cs": "32f96025d1872b509da5804c02d037df89d40ffaaef0bf37db7ddac6986c8925",
      "docs/EPOCH-UNCERTAINTY-PROTOCOL.md": "4b11867e314c37aaa0c97e09d955a071d011ff88e9740000cb1203d6117f2a99",
      "sim/tests/epoch_uncertainty.py": "98a03d55d5615f8e6213b2ca1418aaa4fa7f81fa44d80e2d8b107254ea747e4d",
      "sim/evidence/epoch-uncertainty-v1/summary.json": "b38df61eb0183e15f49b1f9fa6d05c620e5c98587439e94bd5556f4a349703c1",
      "FINDINGS.md": "f730118876a075d821ca542fb3cb0d769e4348137909e96c9656ab20e2376f9d"
    },
    "errors": [],
    "rows": [
      [
        "0 yr",
        95.25146484375
      ],
      [
        "10 yr",
        95.32470703125
      ],
      [
        "100 yr",
        95.27587890625
      ],
      [
        "300 yr",
        95.32470703125
      ],
      [
        "1000 yr",
        95.1171875
      ]
    ]
  },
  "S06": {
    "kind": "Synthetic",
    "title": "Fingerprint comparison",
    "scope": "Squared distances for the base OBS fixture. F007 addresses a separate cross-covariance sensitivity control.",
    "report": "docs/FINGERPRINT-EVIDENCE-PLAN.md",
    "code": [
      "sim/src/Application/RankAudit.cs",
      "sim/src/Application/CovarianceDistance.cs"
    ],
    "test": "sim/tests/evaluation.py",
    "protocol": "sim/protocols/s06-control.json",
    "result": "sim/evidence/2026-12-12/rank.json",
    "finding": "F007",
    "hashes": {
      "docs/FINGERPRINT-EVIDENCE-PLAN.md": "b11d65378b4932199b72cd06a04ee2492541af79075cdf7da7f52900065983a3",
      "sim/src/Application/RankAudit.cs": "ff62f4e563b9883f234c374251d3d34a9ba1df2de3cccb977a43d82e8a19e07b",
      "sim/src/Application/CovarianceDistance.cs": "7778f2fd5d632d84ebb840b50d8dbdb2018e8f3115e9377194a0d02e7c2b3082",
      "sim/protocols/s06-control.json": "b29681b4ad86d9106a21fa594b368e5ed33ce0f224f2cdc36d65139957d750b1",
      "sim/tests/evaluation.py": "cd6d46531c6e3b89ac3897c719300cc28e8f485e29948b58116509f1951e2ee8",
      "sim/evidence/2026-12-12/rank.json": "67f1a67dc54524501a5f8595f237d85c8d7afb21668e62800f365893fe688697",
      "FINDINGS.md": "1923cdf671ad9cc00d0d971c53b5be74e2d890653f33733e11ea88d421351ce8"
    },
    "errors": [],
    "rows": [
      [
        "A",
        1.0666666666666667
      ],
      [
        "B",
        4.266666666666667
      ],
      [
        "C",
        17.066666666666663
      ]
    ]
  }
}
