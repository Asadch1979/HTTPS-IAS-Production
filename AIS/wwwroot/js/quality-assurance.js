(() => {
 'use strict';
 const root=document.getElementById('qa-workspace'); if(!root) return;
 const cluster=document.getElementById('qa-cluster'), period=document.getElementById('qa-period'), engagement=document.getElementById('qa-engagement'), status=document.getElementById('qa-status'), results=document.getElementById('qa-results');
 let generation=0;
 function reset(select,label) { select.replaceChildren(new Option(label,'')); select.disabled=true; }
 async function read(operation, extra={}) {
  const query=new URLSearchParams({operation,...extra});
  if(cluster.value) query.set('cluster',cluster.value);
  if(period.value) query.set('period',period.value);
  if(engagement.value) query.set('engagement',engagement.value);
  const response=await fetch(root.dataset.endpoint+'?'+query,{credentials:'same-origin',headers:{Accept:'application/json'}});
  if(!response.ok || !response.headers.get('content-type')?.includes('application/json')) throw new Error('QA information could not be retrieved. Access or database configuration may be unavailable.');
  return response.json();
 }
 async function options(operation,select,key,label,version) {
  try { const data=await read(operation); if(version!==generation)return;
   (data.IO_CURSOR||[]).forEach(row=>select.add(new Option(row[label],row[key]))); select.disabled=false; status.textContent='';
  } catch(error) { if(version===generation)status.textContent=error.message; }
 }
 function table(rows,title) {
  const heading=document.createElement('h4'); heading.textContent=title; results.append(heading);
  if(!rows.length) { const empty=document.createElement('p'); empty.textContent='Not available or not recorded.'; results.append(empty); return; }
  const table=document.createElement('table'); table.className='table table-striped'; const head=table.createTHead().insertRow();
  Object.keys(rows[0]).forEach(key=>{const th=document.createElement('th');th.textContent=key.replaceAll('_',' ');head.append(th);});
  const body=table.createTBody(); rows.forEach(row=>{const tr=body.insertRow();Object.entries(row).forEach(([key,value])=>{const cell=tr.insertCell();cell.textContent=value==null?'Not available':String(value);if(key==='OBS_ID'){const button=document.createElement('button');button.className='btn btn-link';button.textContent='Details';button.onclick=()=>load('Details',{observation:value});cell.append(button);}});}); results.append(table);
 }
 async function load(operation,extra={}) { const version=++generation;results.replaceChildren();status.textContent='Loading…';try {const data=await read(operation,extra);if(version!==generation)return;Object.entries(data).forEach(([name,rows])=>table(rows,name));status.textContent='Original audit data / authorized QA summaries';}catch(error){if(version===generation)status.textContent=error.message;} }
 cluster.onchange=()=>{const version=++generation;reset(period,'Select period');reset(engagement,'Select engagement');results.replaceChildren();if(cluster.value)options('Periods',period,'PERIOD_ID','AUDIT_PERIOD',version);};
 period.onchange=()=>{const version=++generation;reset(engagement,'Select engagement');results.replaceChildren();if(period.value)options('Engagements',engagement,'ENG_ID','DISPLAY_TEXT',version);};
 engagement.onchange=()=>{generation++;results.replaceChildren();status.textContent=engagement.value?'Select a review step.':'Select an engagement.';};
 root.querySelectorAll('[data-step]').forEach(button=>button.onclick=()=>{generation++;results.replaceChildren();if(!engagement.value){status.textContent='Select an engagement first.';return;}if(button.dataset.step==='Observations')load('Observations');else status.textContent=button.dataset.step+': dedicated authorized retrieval is pending database integration.';});
 root.querySelectorAll('[data-operation]').forEach(button=>button.onclick=()=>load(button.dataset.operation));
 options('Clusters',cluster,'AUDIT_CLUSTER_ID','AUDIT_CLUSTER',generation);
})();
