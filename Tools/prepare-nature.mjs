// npm install --prefix Logs/asset-tools @gltf-transform/core @gltf-transform/functions meshoptimizer
// Raw 1k Poly Haven glTF files live in Logs/nature-raw/<asset>/<asset>.gltf.
import {NodeIO} from '../Logs/asset-tools/node_modules/@gltf-transform/core/dist/index.js';
import {ALL_EXTENSIONS} from '../Logs/asset-tools/node_modules/@gltf-transform/extensions/dist/index.js';
import {weld, simplify, dedup, prune} from '../Logs/asset-tools/node_modules/@gltf-transform/functions/dist/index.js';
import {MeshoptSimplifier} from '../Logs/asset-tools/node_modules/meshoptimizer/index.js';
import fs from 'node:fs/promises';
await MeshoptSimplifier.ready;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const names = ['tree_small_02','fern_02','rock_moss_set_01','tree_stump_01','flower_heliophila','dead_tree_trunk'];
const stats = [];
for (const name of names) {
    const doc = await io.read('Logs/nature-raw/'+name+'/'+name+'.gltf');
    const triangles = () => doc.getRoot().listMeshes().reduce((n,m)=>n+m.listPrimitives().reduce((n,p)=>n+(p.getIndices()?.getCount() ?? p.getAttribute('POSITION').getCount())/3,0),0);
    const before = triangles();
    for (const mat of doc.getRoot().listMaterials()) if(name === 'tree_small_02') mat.setAlphaMode('OPAQUE');
    await doc.transform(weld(), simplify({simplifier:MeshoptSimplifier,ratio:name === 'tree_small_02' ? .008 : name === 'fern_02' ? .35 : .08,error:name === 'tree_small_02' ? .08 : .025}), dedup(), prune());
    await io.write('Assets/Resources/Nature/Models/'+name+'.glb', doc);
    stats.push({asset:name,trianglesBefore:before,trianglesAfter:triangles(),source:'https://polyhaven.com/a/'+name,license:'CC0'});
    console.log(stats.at(-1));
    if(name==='tree_small_02') {
        const near=await io.read('Logs/nature-raw/'+name+'/'+name+'.gltf');
        for(const mat of near.getRoot().listMaterials()) mat.setAlphaMode('OPAQUE');
        await near.transform(weld(),simplify({simplifier:MeshoptSimplifier,ratio:.035,error:.025}),dedup(),prune());
        await io.write('Assets/Resources/Nature/Models/tree_small_02_near.glb',near);
    }
}
await fs.writeFile('Tools/nature-assets.json', JSON.stringify(stats,null,2));
