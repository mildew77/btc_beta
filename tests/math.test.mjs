import test from 'node:test'
import assert from 'node:assert/strict'
import { equivalent, navModel, usable } from '../web/src/math.mjs'
test('linked amounts preserve dollar sensitivity across securities',()=>{
 const target=250*2.4
 for(const beta of [1,1.8,.12,.65,2.4]) assert.ok(Math.abs(equivalent(target,beta)*beta-target)<1e-8)
 assert.equal(equivalent(1000,2),500)
})
test('unstable and missing betas cannot produce a long-only equivalent',()=>{
 for(const beta of [null,undefined,NaN,Infinity,0,-1,.05]){assert.equal(usable(beta),false);assert.equal(equivalent(1,beta),null)}
 assert.equal(equivalent(0,1.5),0)
})
test('all preferred claims reduce residual NAV',()=>{
 assert.deepEqual(navModel(100,10,0,20,[5,10,15]),{nav:60,claims:30,amplification:100/60})
 assert.equal(navModel(100,0,0,50,[60]).amplification,null)
 assert.equal(navModel(100,0,0,0,[-1]),null)
})
