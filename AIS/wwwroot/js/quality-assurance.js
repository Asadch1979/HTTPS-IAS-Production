(() => {
 'use strict';
 const root=document.getElementById('qa-workspace'); if(!root)return;
 const el=id=>document.getElementById('qa-'+id), cluster=el('cluster'), period=el('period'), engagement=el('engagement'), status=el('status'), results=el('results');
 let epoch=0, request=0,  engagementRows=[], exerciseRows=[]; let source=null; let dirty=false; const prior=new Map();
 function reset(select,label){if(!select)return;select.replaceChildren(new Option(label,''));select.disabled=true;}
 function invalidate(){clearDraft();source=null;exerciseRows=[];if(el('open-dashboard'))el('open-dashboard').hidden=true;root.operationalReview?.reset();delete root.dataset.engId;delete root.dataset.qaId;if(el('active-step'))el('active-step').textContent='Select a review step.';epoch++;request++;results.replaceChildren();status.textContent='';el('exercise-details')?.replaceChildren();reset(el('exercise'),'Select an engagement first');if(el('observation-tabs'))el('observation-tabs').hidden=true;if(el('source'))el('source').value='Engagement-level';}
 async function read(operation,extra={}){
  const query=new URLSearchParams(extra);
  if(cluster.value)query.set('cluster',cluster.value);if(period.value)query.set('period',period.value);if(engagement.value&&operation!=='Available')query.set('engagement',engagement.value);

  const endpoint=root.querySelector('[data-qa-endpoint="'+operation+'"]').value; const response=await fetch(endpoint+'?'+query,{credentials:'same-origin',headers:{Accept:'application/json','X-Requested-With':'XMLHttpRequest'}});
  if(!response.ok)throw new Error(response.status===403?'You do not have permission for this information.':'QA information is unavailable. Please contact support if the problem continues.');
  if(!response.headers.get('content-type')?.includes('application/json'))throw new Error('Your session may have expired.');return response.json();
 }
 async function options(operation,select,key,label){const version=epoch;try{const data=await read(operation);if(version!==epoch)return;const rows=data||[];rows.forEach(row=>select.add(new Option(row[label],row[key])));select.disabled=false;if(operation==='Engagements')engagementRows=rows;}catch(error){if(version===epoch)status.textContent=error.message;}}
 function table(rows,title,target=results){
 const columns={Performance:['PPNO','EMPLOYEE_NAME','AUDIT_CLUSTER','AUDIT_PERIOD','EXERCISES_ASSIGNED','EXERCISES_INITIATED','EXERCISES_COMPLETED','EXERCISES_PENDING','EXERCISES_OVERDUE','COMPLETION_PCT','AVG_COMPLETION_DAYS','STEPS_COMPLETED','QA_OBSERVATIONS_RAISED'],Progress:['QA_ID','ENG_ID','ENTITY_NAME','AUDIT_CLUSTER','AUDIT_PERIOD','ASSIGNED_TO_PPNO','ASSIGNED_ON','TARGET_DATE','INITIATED_ON','COMPLETED_ON','COMPLETED_STEPS','APPLICABLE_STEPS','PROGRESS_PCT','QA_OBSERVATIONS','EXERCISE_STATUS','OVERDUE_DAYS'],Coverage:['AUDIT_CLUSTER','AUDIT_PERIOD','ELIGIBLE_ENGAGEMENTS','SELECTED_ENGAGEMENTS','REVIEWED_ENGAGEMENTS','PENDING_ENGAGEMENTS','COVERAGE_PCT','TOTAL_EXERCISES','REPEAT_EXERCISES','QA_OBSERVATIONS']};
 // Keep full rows for navigation; only project the visible column list.
  const section=document.createElement('section');target.append(section);const heading=document.createElement('h4');heading.textContent=title;section.append(heading);
  if(!rows.length){const empty=document.createElement('p');empty.textContent='Not available or not recorded.';section.append(empty);return;}
  const search=document.createElement('input');search.type='search';search.className='form-control mb-2';search.placeholder='Search these records';search.setAttribute('aria-label','Search '+title);section.append(search);
  const grid=document.createElement('table');grid.className='table table-striped';section.append(grid);const keys=columns[title]||Object.keys(rows[0]);const head=grid.createTHead().insertRow();keys.forEach(key=>{const th=document.createElement('th');th.textContent=key.replaceAll('_',' ');head.append(th);});const body=grid.createTBody();
  const previous=document.createElement('button'),next=document.createElement('button'),count=document.createElement('span');previous.textContent='Previous';next.textContent='Next';previous.className=next.className='btn btn-outline-secondary m-1';section.append(previous,count,next);let page=0;
  function draw(){const term=search.value.toLowerCase(),filtered=rows.filter(row=>Object.values(row).some(value=>String(value??'').toLowerCase().includes(term)));const pages=Math.max(1,Math.ceil(filtered.length/25));page=Math.min(page,pages-1);body.replaceChildren();filtered.slice(page*25,page*25+25).forEach(row=>{const tr=body.insertRow();keys.forEach(key=>{const cell=tr.insertCell();cell.textContent=row[key]==null?'Not available':String(row[key]);if(key==='PROGRESS_PCT'&&row[key]!=null){const meter=document.createElement('progress');meter.max=100;meter.value=Number(row[key]);meter.setAttribute('aria-label','QA progress');cell.append(meter);}if(title==='Available' && key==='ENG_ID'){
   const claim=document.createElement('button');
   claim.textContent='Assign to Me';
   claim.className='btn btn-primary ms-2';
   claim.disabled=true;
   claim.title='Awaiting atomic assignment integration';
   cell.append(claim);
  }
  if(key==='QA_ID'&&title!=='Selected QA exercise'){const link=document.createElement('a');link.className='btn btn-link';link.textContent='Review exercise';const url=new URL(root.dataset.screen==='Assignment'?'Assignment':'Dashboard',location.href);url.search=new URLSearchParams({cluster:row.AUDIT_CLUSTER_ID||cluster.value,period:row.PERIOD_ID||period.value,engagement:row.ENG_ID,qa:row.QA_ID}).toString();link.href=url.href;cell.append(link);}});});count.textContent=` ${filtered.length} records · Page ${page+1} of ${pages} `;previous.disabled=page===0;next.disabled=page===pages-1;}
  search.oninput=()=>{page=0;draw();};previous.onclick=()=>{page--;draw();};next.onclick=()=>{page++;draw();};draw();
 }
 async function load(operation){
  const version=epoch,id=++request;
  results.replaceChildren();
  status.textContent='Loading…';
  try {
   const exercises=['Progress','Mine','Pending','Overdue','Findings'].includes(operation);
   const data=await read(exercises?'Progress':operation,operation==='Mine'?{mine:true}:{});
   if(version!==epoch||id!==request)return;
   const officer=el('officer-filter')?.value.trim();
   let rows=data;
   if(officer&&(exercises||operation==='Performance'))
    rows=rows.filter(row=>String(row.ASSIGNED_TO_PPNO??row.PPNO)===officer);
   if(exercises&&engagement.value)rows=rows.filter(row=>String(row.ENG_ID)===engagement.value);
   if(operation==='Pending')rows=rows.filter(row=>row.EXERCISE_STATUS==='SUBMITTED_FOR_REVIEW');
   if(operation==='Overdue')rows=rows.filter(row=>Number(row.OVERDUE_FLAG)===1&&!['CANCELLED','COMPLETED'].includes(row.EXERCISE_STATUS));
   if(operation==='Findings')rows=rows.filter(row=>Number(row.QA_OBSERVATIONS)>0);
   table(rows,operation);
   status.textContent=operation==='Findings'?'Observation counts by exercise. Individual findings await integration.':'';
  } catch(error){
   if(version===epoch&&id===request)status.textContent=operation==='Available'?'Availability could not be retrieved. Self-assignment awaits database integration.':error.message;
  }
 }
 async function selected(){
  invalidate();
  const row=engagementRows.find(item=>String(item.ENG_ID)===engagement.value);
  if(!row)return;
  root.dataset.engId=engagement.value;
  if(!el('exercise'))return;
  const version=epoch, initialRequest=request;
  try {
   const data=await read('Progress',{mine:true});
   if(version!==epoch)return;
   exerciseRows=(data||[]).filter(item=>String(item.ENG_ID)===engagement.value);
   const select=el('exercise');
   reset(select,'Select an assigned exercise');
   exerciseRows.forEach(item=>select.add(new Option('QA '+item.QA_ID+' — '+(item.EXERCISE_STATUS??'Status unavailable'),item.QA_ID)));
   select.disabled=false;
   if(request===initialRequest)status.textContent=exerciseRows.length?'Select a QA exercise.':'No current assignment.';
  } catch(error){if(version===epoch&&request===initialRequest)status.textContent=error.message;}
 }
 cluster.onchange=async()=>{invalidate();engagementRows=[];reset(period,'Select period');reset(engagement,'Select engagement');if(cluster.value)await options('Periods',period,'PERIOD_ID','AUDIT_PERIOD');};
 period.onchange=async()=>{invalidate();engagementRows=[];reset(engagement,'Select engagement');if(period.value)await options('Engagements',engagement,'ENG_ID','DISPLAY_TEXT');};engagement.onchange=selected;
 if(el('exercise'))el('exercise').onchange=()=>{source=null;root.dataset.qaId=el('exercise').value;el('exercise-details').replaceChildren();const row=exerciseRows.find(item=>String(item.QA_ID)===el('exercise').value);const link=el('open-dashboard');
  link.hidden=!row;
  if(row){
   table([row],'Selected QA exercise',el('exercise-details'));
   const url=new URL('Dashboard',location.href);
   url.search=new URLSearchParams({cluster:cluster.value,period:period.value,engagement:engagement.value,qa:row.QA_ID});
   link.href=url.href;
  }};
 function chooseObservation(id){
  if(dirty&&!confirm('Discard unsaved QA form contents?'))return false;
  clearDraft();
  source={obsId:id,engId:engagement.value,sourceType:'AUDIT_OBSERVATION'};
  root.dataset.sourceId=id;
  root.dataset.sourceType=source.sourceType;
  if(el('source'))el('source').value='Original audit observation '+id;
  return true;
 }
 function reviewStep(step,tab){
  if(dirty&&!confirm('Discard unsaved QA form contents?'))return;
  clearDraft();
  request++;
  if(!engagement.value){status.textContent='Select an engagement first.';return;}
  if(el('active-step'))el('active-step').textContent=step+' — review progress unavailable until detail integration.';
  if(el('source'))el('source').value=step+' / engagement '+engagement.value;
  const key={'Working Papers':'WorkingPapers','Risk Register':'Risk','Final Report':'FinalReport'}[step];
  if(key){
   root.operationalReview.reset();
   results.append(document.getElementById('qa-template-'+key).content.cloneNode(true));
   status.textContent='Read-only '+step;
   if(key==='WorkingPapers')window.mountQAWorkingPaper(results.querySelector('[data-qa-paper]'),engagement.value,read,table);
  }else{
   root.operationalReview.open(step==='Exception Reports'?'Exceptions':step,tab,chooseObservation);
  }
 }
 root.querySelectorAll('[data-step]').forEach(button=>button.onclick=()=>reviewStep(button.dataset.step));
 root.querySelectorAll('[data-observation-tab]').forEach(button=>button.onclick=()=>reviewStep('Observations',button));
 root.querySelectorAll('[data-operation]').forEach(button=>button.onclick=()=>load(button.dataset.operation));
 root.querySelectorAll('[data-monitor]').forEach(button=>button.onclick=()=>{if(button.dataset.monitor==='Overview'){overview();return;}request++;results.replaceChildren();status.textContent=button.dataset.monitor==='Findings'?'Independent QA observation analysis and recurring deficiency retrieval are pending integration.':'Summary KPIs and severity breakdown are pending integration. Use the exercise, staff and coverage tabs for supplied database metrics; missing indicators are not zero.';});
 if(el('load-officers'))el('load-officers').onclick=()=>{reset(el('officer'),'Select officer');options('Staff',el('officer'),'PPNO','EMPLOYEE_NAME');};
 async function overview(){const version=epoch,id=++request;results.replaceChildren();status.textContent='Loading summary…';try{const [progress,coverage]=await Promise.all([read('Progress'),read('Coverage')]);if(version!==epoch||id!==request)return;const officer=el('officer-filter')?.value.trim();const rows=(progress||[]).filter(row=>row.EXERCISE_STATUS!=='CANCELLED'&&(!engagement.value||String(row.ENG_ID)===engagement.value)&&(!officer||String(row.ASSIGNED_TO_PPNO)===officer));const cover=coverage||[];const sum=(items,key)=>items.reduce((total,row)=>total+Number(row[key]??0),0);const eligible=sum(cover,'ELIGIBLE_ENGAGEMENTS'),reviewed=sum(cover,'REVIEWED_ENGAGEMENTS');const cards=[['Eligible engagements (cluster/period)',eligible],['Distinct reviewed engagements (cluster/period)',reviewed],['Coverage (cluster/period)',eligible?((100*reviewed/eligible).toFixed(2)+'%'):'Not applicable'],['Assigned exercises',rows.length],['Not initiated',rows.filter(row=>!row.INITIATED_ON).length],['In progress',rows.filter(row=>row.EXERCISE_STATUS==='IN_PROGRESS').length],['Submitted for review',rows.filter(row=>row.EXERCISE_STATUS==='SUBMITTED_FOR_REVIEW').length],['Referred back',rows.filter(row=>row.EXERCISE_STATUS==='REFERRED_BACK').length],['Completed',rows.filter(row=>row.EXERCISE_STATUS==='COMPLETED').length],['Pending',rows.filter(row=>row.EXERCISE_STATUS!=='COMPLETED').length],['Overdue',sum(rows,'OVERDUE_FLAG')],['QA observations',sum(rows,'QA_OBSERVATIONS')],['Severity breakdown','Unavailable']];const grid=document.createElement('div');grid.className='row';cards.forEach(([label,value])=>{const card=document.createElement('div');card.className='col-md-3 card p-3';const title=document.createElement('h5');title.textContent=label;const number=document.createElement('strong');number.textContent=String(value);card.append(title,number);grid.append(card);});results.append(grid);status.textContent='Cancelled exercises excluded. Officer filter applies to exercise metrics; coverage uses the complete cluster/period population.';}catch(error){if(version===epoch&&id===request)status.textContent=error.message;}}
 root.querySelectorAll('[data-report-format]').forEach(button=>button.onclick=async()=>{const query=new URLSearchParams({code:el('report-code').value,format:button.dataset.reportFormat});if(cluster.value)query.set('cluster',cluster.value);if(period.value)query.set('period',period.value);if(el('report-code').value!=='Coverage'&&el('officer-filter')?.value)query.set('officer',el('officer-filter').value);const url=root.querySelector('[data-qa-endpoint="Report"]').value+'?'+query;if(button.dataset.reportFormat!=='html'){location.assign(url);return;}const id=++request;results.replaceChildren();try{const response=await fetch(url,{headers:{'X-Requested-With':'XMLHttpRequest'}});if(!response.ok||response.redirected||!response.headers.get('content-type')?.includes('text/html'))throw new Error('Report unavailable or access denied.');const html=await response.text();const document=new DOMParser().parseFromString(html,'text/html');if(!document.querySelector('[data-qa-report]'))throw new Error('Unexpected report response. Reload your session.');if(id===request)results.innerHTML=html;}catch(error){if(id===request)status.textContent=error.message;}});
 function clearDraft(){root.querySelectorAll('[data-qa-draft] textarea,[data-qa-draft] input:not([readonly]),[data-qa-draft] select:not(#qa-exercise)').forEach(input=>{if(input.tagName==='SELECT')input.selectedIndex=0;else input.value='';});dirty=false;source=null;delete root.dataset.sourceId;delete root.dataset.sourceType;}
 root.addEventListener('input',event=>{if(event.target.closest('[data-qa-draft]')&&event.target.id!=='qa-exercise'&&!event.target.readOnly&&!event.target.disabled)dirty=true;});
 root.addEventListener('focusin',event=>{if(event.target.matches('#qa-cluster,#qa-period,#qa-engagement,#qa-exercise'))prior.set(event.target,event.target.value);});
 root.addEventListener('change',event=>{if(!event.target.matches('#qa-cluster,#qa-period,#qa-engagement,#qa-exercise'))return;if(dirty&&!confirm('Discard unsaved QA form contents? Nothing has been saved.')){event.target.value=prior.get(event.target)||'';event.stopImmediatePropagation();return;}clearDraft();request++;prior.set(event.target,event.target.value);},true);
 window.addEventListener('beforeunload',event=>{if(dirty){event.preventDefault();event.returnValue='';}});
 if(el('officer-filter'))el('officer-filter').onchange=()=>{request++;results.replaceChildren();status.textContent='Officer filter changed. Select a tab or generate the report.';};
 async function initialize(){
 if(el('officer-filter')){try{const data=await read('Staff');const staff=data||[];const populate=()=>{const selected=el('officer-filter').value,term=el('officer-search').value.toLowerCase();el('officer-filter').replaceChildren(new Option('All officers',''));staff.filter(row=>(row.EMPLOYEE_NAME+' '+row.PPNO).toLowerCase().includes(term)).forEach(row=>el('officer-filter').add(new Option(row.EMPLOYEE_NAME+' ('+row.PPNO+')',row.PPNO)));el('officer-filter').value=selected;};el('officer-search').oninput=populate;populate();}catch(error){status.textContent=error.message;}}await options('Clusters',cluster,'AUDIT_CLUSTER_ID','AUDIT_CLUSTER');const query=new URLSearchParams(location.search);if(query.get('cluster')){cluster.value=query.get('cluster');if(cluster.value){const expected=epoch+1;await cluster.onchange();if(epoch!==expected)return;period.value=query.get('period')||'';if(period.value){await period.onchange();if(epoch!==expected+1)return;engagement.value=query.get('engagement')||'';if(engagement.value){await selected();if(epoch!==expected+2)return;if(query.get('qa')&&el('exercise')){el('exercise').value=query.get('qa');el('exercise').onchange();}}}}}
    }
    initialize().then(()=>{
     if(root.dataset.screen==='Assignment'&&!engagement.value)load('Mine');
     if(root.dataset.screen==='Monitoring')overview();
    });
})();
