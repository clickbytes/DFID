// Exercise the same geometry builder as the browser, without a WebGL context.
const assert = require('node:assert/strict')
const fs = require('node:fs')
const path = require('node:path')
const vm = require('node:vm')
const THREE = require('./vendor/three.min.js')
const read = file => fs.readFileSync(path.join(__dirname, file), 'utf8')
const studies = JSON.parse(read('studies.json'))
const context = vm.createContext({ THREE })
for (const file of ['catalog.js', 'model.js']) vm.runInContext(read(file), context, {filename: file})
const assemblies = vm.runInContext('buildInstrument(new THREE.Scene())', context)
const ids = new Set()
const meshes = new Set()
for (const item of assemblies) {
  assert(item.components.length > 1, item.id)
  assert.equal(item.group.children.length, item.components.length, item.id)
  for (const part of [item, ...item.components]) {
    assert(!ids.has(part.id), part.id)
    ids.add(part.id)
    assert(studies[part.study], part.study)
    assert(part.name && part.role && part.meshes.length, part.id)
    assert(part.center.toArray().every(Number.isFinite), part.id)
    if (part.parent) {
      for (const mesh of part.meshes) {
        assert(mesh.isMesh && !meshes.has(mesh), part.id)
        meshes.add(mesh)
      }
    }
  }
}
for (const id of vm.runInContext('Object.keys(catalog)', context)) assert(ids.has(id), id)
for (const variant of ['host', 'local']) {
  const enabled = assemblies.filter(item => !item.variant || item.variant === variant)
  const count = enabled.flatMap(item => item.components).length
  assert(count >= 50, variant)
  console.log(variant, enabled.length, 'assemblies,', count, 'selectable components')
}
