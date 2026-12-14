const pages = [
  { id:'overview', label:'نظرة عامة', icon:'◫', group:'admin' },
  { id:'products', label:'المنتجات', icon:'◈', group:'admin' },
  { id:'variants', label:'نسخ المنتجات', icon:'▤', group:'admin' },
  { id:'attributes', label:'الاختيارات والقيم', icon:'◎', group:'admin' },
  { id:'categories', label:'التصنيفات', icon:'▦', group:'admin' },
  { id:'brands', label:'البراندات', icon:'✦', group:'admin' },
  { id:'companies', label:'الشركات', icon:'▣', group:'admin' },
  { id:'roles', label:'الأدوار والصلاحيات', icon:'♙', group:'admin' },
  { id:'images', label:'صور المنتجات', icon:'▧', group:'admin', planned:true },
  { id:'publishing', label:'نشر المنتجات', icon:'◉', group:'admin', planned:true },
  { id:'orders-admin', label:'إدارة الطلبات', icon:'▥', group:'admin', planned:true },
  { id:'storefront', label:'تصفح المنتجات', icon:'⌂', group:'customer', planned:true },
  { id:'product-details', label:'تفاصيل المنتج', icon:'◇', group:'customer', planned:true },
  { id:'cart', label:'السلة', icon:'▱', group:'customer', planned:true },
  { id:'addresses', label:'العناوين', icon:'⌖', group:'customer', planned:true },
  { id:'checkout', label:'إتمام الطلب', icon:'✓', group:'customer', planned:true },
  { id:'my-orders', label:'طلباتي', icon:'▤', group:'customer', planned:true },
  { id:'account', label:'الحساب والدخول', icon:'♙', group:'customer' }
];

const state = { token:null, refreshToken:null, refreshPromise:null, user:null, apiBase:'http://127.0.0.1:5188', cache:{}, current:'overview', entityEdit:null, variantProduct:null, variantEdit:null, selectedAttribute:null };
const demoCatalog = {
  companies:[{id:1,name:'مجموعة أورا',website:'https://example.com',isActive:true},{id:2,name:'نوفا للتجارة',website:'https://example.com',isActive:true}],
  brands:[{id:1,name:'أورا',companyId:1,isActive:true},{id:2,name:'نوفا',companyId:2,isActive:true},{id:3,name:'بيلا',companyId:1,isActive:true}],
  categories:[{id:1,name:'إلكترونيات',slug:'electronics',parentCategoryId:null,isActive:true},{id:2,name:'ملابس',slug:'clothing',parentCategoryId:null,isActive:true},{id:3,name:'منزل',slug:'home',parentCategoryId:null,isActive:true}],
  products:[{id:1,name:'سماعة لاسلكية أورا',slug:'aura-headphones',brandId:1,categoryId:1,isActive:true,isFeatured:true},{id:2,name:'تيشيرت قطن أساسي',slug:'basic-cotton-tee',brandId:2,categoryId:2,isActive:true,isFeatured:false},{id:3,name:'ماكينة قهوة صغيرة',slug:'mini-coffee-maker',brandId:3,categoryId:3,isActive:true,isFeatured:true}],
  attributes:[{id:'11111111-1111-4111-8111-111111111111',name:'color',displayName:'اللون',isActive:true},{id:'22222222-2222-4222-8222-222222222222',name:'size',displayName:'المقاس',isActive:true}],
  roles:[{id:'33333333-3333-4333-8333-333333333333',name:'Admin'},{id:'44444444-4444-4444-8444-444444444444',name:'Customer'}]
};
const demoValues={
  '11111111-1111-4111-8111-111111111111':[{id:'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa',value:'أسود',sortOrder:1},{id:'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb',value:'أبيض',sortOrder:2}],
  '22222222-2222-4222-8222-222222222222':[{id:'cccccccc-cccc-4ccc-8ccc-cccccccccccc',value:'متوسط',sortOrder:1},{id:'dddddddd-dddd-4ddd-8ddd-dddddddddddd',value:'كبير',sortOrder:2}]
};
const demoVariants={
  1:[{id:'eeeeeeee-eeee-4eee-8eee-eeeeeeeeeeee',productId:1,sku:'AURA-BLK',barcode:'',price:1299,stockQuantity:12,isActive:true,options:[{attributeId:'11111111-1111-4111-8111-111111111111',attributeName:'اللون',value:'أسود',valueId:'aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa'}]},
     {id:'ffffffff-ffff-4fff-8fff-ffffffffffff',productId:1,sku:'AURA-WHT',barcode:'',price:1299,stockQuantity:7,isActive:true,options:[{attributeId:'11111111-1111-4111-8111-111111111111',attributeName:'اللون',value:'أبيض',valueId:'bbbbbbbb-bbbb-4bbb-8bbb-bbbbbbbbbbbb'}]}],
  2:[{id:'99999999-9999-4999-8999-999999999999',productId:2,sku:'TEE-M',barcode:'',price:449,stockQuantity:20,isActive:true,options:[{attributeId:'22222222-2222-4222-8222-222222222222',attributeName:'المقاس',value:'متوسط',valueId:'cccccccc-cccc-4ccc-8ccc-cccccccccccc'}]}],
  3:[{id:'88888888-8888-4888-8888-888888888888',productId:3,sku:'COFFEE-STD',barcode:'',price:2390,stockQuantity:5,isActive:true,options:[]}]
};
const main = document.getElementById('main');
const authDialog = document.getElementById('auth-dialog');
const escapeHtml = value => String(value ?? '').replace(/[&<>"']/g, char => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[char]));
const h = escapeHtml;
const page = id => pages.find(x => x.id === id) || pages[0];
const statusTag = live => `<span class="screen-badge ${live?'ready':''}">${live?'متصل بالـ API':'بانتظار الـ API'}</span>`;
const icons = { products:'◈', categories:'▦', brands:'✦', companies:'▣', attributes:'◎', variants:'▤', roles:'♙' };

function nav() {
  for (const group of ['admin','customer']) {
    document.getElementById(group+'-nav').innerHTML = pages.filter(x=>x.group===group).map(x=>
      `<a href="#${x.id}" class="${state.current===x.id?'active':''}"><span class="nav-icon">${x.icon}</span><span>${x.label}</span>${x.planned?'<small class="soon">قريبًا</small>':''}</a>`).join('');
  }
  document.getElementById('crumb-title').textContent = page(state.current).label;
  document.getElementById('account-label').textContent = state.user ? state.user.fullName : 'ربط API الحقيقي';
}

function heading(eyebrow,title,description,actions='') {
  return `<div class="page-heading"><div><div class="eyebrow">${eyebrow}</div><h1>${title}</h1><p>${description}</p></div><div class="heading-actions">${actions}</div></div>`;
}
function empty(title,body,icon='◈') { return `<div class="empty-state"><div class="empty-illustration">${icon}</div><h3>${title}</h3><p>${body}</p></div>`; }
function toast(message) { const el=document.getElementById('toast'); el.textContent=message; el.classList.add('show'); clearTimeout(toast.timer); toast.timer=setTimeout(()=>el.classList.remove('show'),3500); }
function errorMessage(error) { return error?.message || 'تعذر إكمال العملية. تأكدي من تشغيل الـ API وصلاحية الحساب.'; }
async function api(path, options={}, retry=true) {
  const headers = { 'Accept-Language':'ar', ...options.headers };
  if (state.token) headers.Authorization = `Bearer ${state.token}`;
  if (options.body) headers['Content-Type']='application/json';
  const response=await fetch(state.apiBase+path,{...options,headers});
  const contentType=response.headers.get('content-type')||'';
  const body=contentType.includes('json')?await response.json():null;
  if (response.status===401 && retry && state.refreshToken && !path.startsWith('/api/auth/')) {
    try {
      state.refreshPromise ??= fetch(state.apiBase+'/api/auth/refresh',{
        method:'POST',headers:{'Content-Type':'application/json'},
        body:JSON.stringify({refreshToken:state.refreshToken})
      }).then(async r=>{if(!r.ok)throw new Error('انتهت الجلسة. سجّلي الدخول مرة أخرى.');return r.json();});
      const renewed=await state.refreshPromise;
      state.token=renewed.accessToken;state.refreshToken=renewed.refreshToken;
      return api(path,options,false);
    } catch(error) {state.token=null;state.refreshToken=null;throw error;}
    finally {state.refreshPromise=null;}
  }
  if (!response.ok) throw new Error(body?.message || (response.status===401?'الجلسة غير صالحة؛ سجّلي الدخول من جديد.':response.status===403?'هذا الحساب لا يملك صلاحية الإدارة.':`تعذر إكمال الطلب (${response.status}).`));
  return body;
}
async function load(name,force=false) {
  if (!state.token) return state.cache[name] ??= demoCatalog[name]?.map(item=>({...item})) || [];
  if (!force && state.cache[name]) return state.cache[name];
  const path={products:'/api/products',categories:'/api/categories',brands:'/api/brands',companies:'/api/companies',attributes:'/api/attributes',roles:'/api/roles'}[name];
  const data=await api(path);state.cache[name]=data;return data;
}
function route() {
  const id=location.hash.slice(1)||'overview';state.current=page(id).id;state.entityEdit=null;state.variantEdit=null;
  nav();document.getElementById('sidebar').classList.remove('open');
  render();main.focus({preventScroll:true});window.scrollTo(0,0);
}
function render() {
  const id=state.current;
  if (id==='overview') return renderOverview();
  if (entityConfigs[id]) return renderEntity(id);
  if (id==='variants') return renderVariants();
  if (id==='roles') return renderRoles();
  if (id==='account') return renderAccount();
  renderPlanned(id);
}

function renderOverview() {
  main.innerHTML = heading('لوحة الإدارة','نظرة عامة على المتجر','شاهدي شكل بيانات المتجر ومسار تجهيز الكتالوج. الأرقام تجريبية في وضع المعاينة.',`<button class="primary-button" id="overview-add">＋ إضافة منتج</button>`) +
    `<div class="status-line ${state.token?'live':''}">${state.token?'بيانات حقيقية من API':'وضع المعاينة · بيانات تجريبية'}</div>
    <section class="hero-card"><div class="hero-copy"><small>مسار تجهيز الكتالوج</small><h2>من بيانات المنتج إلى نسخة جاهزة للبيع</h2><p>أنشئي الشركة والبراند والتصنيف، ثم المنتج، وبعدها الاختيارات والنسخ بالسعر والمخزون. الصور والنشر ضمن الخطوات القادمة.</p><a class="primary-button" href="#products">افتحي المنتجات ←</a></div><div class="hero-art"><div class="hero-tiles"><i></i><i></i><i></i></div></div></section>
    <section class="metric-grid" id="metrics">${['products','variants','categories','brands'].map(k=>`<div class="card metric"><div class="metric-top"><span class="metric-label">${{products:'المنتجات',variants:'نسخ المنتجات',categories:'التصنيفات',brands:'البراندات'}[k]}</span><span class="metric-icon">${icons[k]}</span></div><strong id="metric-${k}">—</strong><small>${state.token?'جارٍ التحميل':'بيانات تجريبية'}</small></div>`).join('')}</section>
    <section class="two-col"><div class="card section-card"><div class="section-title"><h2>ترتيب تجهيز المنتج</h2><a href="#variants">إدارة النسخ ←</a></div><div class="steps">${[['1','الشركة والبراند','لتحديد هوية المنتج'],['2','التصنيف','لتنظيم عرض المنتجات'],['3','المنتج الأساسي','الاسم والوصف والربط'],['4','الاختيارات والنسخ','السعر والمخزون والرمز لكل نسخة'],['5','الصور والنشر','مسارات خلفية قادمة']].map(x=>`<div class="step"><div class="step-num">${x[0]}</div><div><strong>${x[1]}</strong><span>${x[2]}</span></div></div>`).join('')}</div></div><div class="card section-card"><div class="section-title"><h2>ما الذي لم يكتمل؟</h2></div><div class="notice"><strong>بلا أرقام مبيعات وهمية</strong>تقارير أكثر البراندات والتصنيفات مبيعًا مؤجلة للمرحلة الثانية. وستظهر هنا بعد اكتمال الطلبات والتقارير.</div><div class="footer-note">الواجهة الحالية تعرض حالة المرحلة الأولى فقط.</div></div></section>`;
  document.getElementById('overview-add').onclick=()=>location.hash='products';
  updateMetrics();
}
async function updateMetrics() {
  try {
    const [products,categories,brands,attributes]=await Promise.all(['products','categories','brands','attributes'].map(k=>load(k)));
    const variants=await Promise.all(products.map(p=>state.token?api(`/api/products/${p.id}/variants`):(demoVariants[p.id]||[])));
    const counts={products:products.length,categories:categories.length,brands:brands.length,variants:variants.reduce((n,list)=>n+list.length,0)};
    for (const [key,count] of Object.entries(counts)) { const el=document.getElementById('metric-'+key);if(el) {el.textContent=count;el.nextElementSibling.textContent=state.token?'من قاعدة البيانات':'بيانات تجريبية';} }
    state.cache.attributes=attributes;
  } catch(error) { toast(errorMessage(error)); }
}

const entityConfigs = {
  companies:{title:'الشركات',description:'الشركة هي المستوى الأعلى الذي يضم البراندات.',path:'/api/companies',columns:[['name','اسم الشركة'],['website','الموقع'],['isActive','الحالة']],fields:[['name','اسم الشركة','text',true],['logoUrl','رابط الشعار','url'],['website','رابط الموقع','url'],['description','الوصف','text'],['isActive','نشطة','checkbox']]},
  brands:{title:'البراندات',description:'كل براند تتبع شركة واحدة، ويمكن ربط منتجات كثيرة بها.',path:'/api/brands',columns:[['name','اسم البراند'],['companyId','الشركة'],['isActive','الحالة']],fields:[['name','اسم البراند','text',true],['companyId','الشركة','companies',true],['logoUrl','رابط الشعار','url'],['description','الوصف','text'],['isActive','نشط','checkbox']]},
  categories:{title:'التصنيفات',description:'تصنيفات رئيسية وفرعية لتنظيم الكتالوج.',path:'/api/categories',columns:[['name','اسم التصنيف'],['slug','الرابط المختصر'],['parentCategoryId','التصنيف الأب'],['isActive','الحالة']],fields:[['name','اسم التصنيف','text',true],['slug','الرابط المختصر','text',true],['parentCategoryId','التصنيف الأب','categories'],['description','الوصف','text'],['imageUrl','رابط الصورة','url'],['isActive','نشط','checkbox']]},
  products:{title:'المنتجات',description:'البيانات المشتركة للمنتج. السعر والمخزون يضافان من صفحة النسخ.',path:'/api/products',columns:[['name','اسم المنتج'],['slug','الرابط المختصر'],['brandId','البراند'],['categoryId','التصنيف'],['isActive','الحالة']],fields:[['name','اسم المنتج','text',true],['slug','الرابط المختصر','text',true],['brandId','البراند','brands',true],['categoryId','التصنيف','categories',true],['shortDescription','وصف مختصر','text'],['description','الوصف الكامل','text'],['isActive','نشط','checkbox'],['isFeatured','مميز','checkbox']]},
  attributes:{title:'الاختيارات والقيم',description:'عرّفي اللون أو المقاس أو المساحة مرة واحدة، ثم اربطي قيمها بنسخ المنتجات.',path:'/api/attributes',columns:[['name','اسم الاختيار'],['displayName','الاسم الظاهر'],['isActive','الحالة']],fields:[['name','اسم الاختيار','text',true],['displayName','الاسم الظاهر','text'],['isActive','نشط','checkbox']]}
};
function contractPanel(path,method,example,response) {
  return `<details class="card contract-panel" open><summary>البيانات المطلوبة من الـ API</summary><p>المسار: <code dir="ltr">${h(path)}</code> · الطريقة: <code>${method}</code></p><small>${method==='GET'?'مثال لبيانات الاستجابة':'مثال لبيانات الإرسال'} · القيم تجريبية.</small><pre dir="ltr">${h(JSON.stringify(example,null,2))}</pre>${response?`<small>البيانات الأساسية التي تستقبلها الواجهة:</small><pre dir="ltr">${h(JSON.stringify(response,null,2))}</pre>`:''}</details>`;
}
function entityExample(id) {
  const record=demoCatalog[id][0];
  return Object.fromEntries(entityConfigs[id].fields.map(([key,,type])=>[key,record[key]??(type==='checkbox'?false:null)]));
}

async function renderEntity(id) {
  const c=entityConfigs[id];
  main.innerHTML=heading('إدارة الكتالوج',c.title,c.description,`<button class="primary-button" id="add-record">＋ إضافة ${id==='products'?'منتج':id==='attributes'?'اختيار':'سجل'}</button>`)+
    `<div class="status-line ${state.token?'live':''}">${state.token?'بيانات مباشرة من الـ API':'وضع المعاينة · التغييرات محلية وغير محفوظة في قاعدة البيانات'}</div>`+
    `<div id="entity-form-area"></div><div class="toolbar"><label class="search"><span>⌕</span><input id="entity-search" type="search" placeholder="ابحثي في هذه الصفحة"></label><button class="secondary-button" id="refresh-records">↻ تحديث</button></div><div id="entity-list" class="card table-card">${empty('جارٍ تحميل البيانات','يرجى الانتظار قليلًا')}</div><div id="entity-extra"></div>${contractPanel(c.path,'POST',entityExample(id),{...demoCatalog[id][0],createdAt:'2026-11-10T10:00:00Z',updatedAt:null})}`;
  document.getElementById('add-record').onclick=()=>showEntityForm(id);
  document.getElementById('refresh-records').onclick=async()=>{if(state.token)delete state.cache[id];await renderEntity(id);};
  try {
    const needed=c.fields.filter(f=>['brands','categories','companies'].includes(f[2])).map(f=>f[2]);
    await Promise.all([load(id),...needed.map(k=>load(k))]);
    drawEntityTable(id);
    document.getElementById('entity-search').oninput=()=>drawEntityTable(id);
  } catch(error) { document.getElementById('entity-list').innerHTML=empty('تعذر تحميل البيانات',h(errorMessage(error)),'!'); }
}
function labelFor(key,id) { const map=state.cache[key]||[];return map.find(x=>x.id===id)?.name || (id?'—':'بدون'); }
function searchText(value) {
  return String(value ?? '').normalize('NFKC').toLocaleLowerCase('ar')
    .replace(/[\u064B-\u065F\u0670\u0640]/g,'')
    .replace(/[أإآٱ]/g,'ا')
    .replace(/ى/g,'ي');
}
function valueCell(record,key) {
  const value=record[key];
  if (key==='isActive') return `<span class="tag ${value?'':'off'}">${value?'نشط':'معطّل'}</span>`;
  if (key==='companyId') return h(labelFor('companies',value));
  if (key==='brandId') return h(labelFor('brands',value));
  if (key==='categoryId'||key==='parentCategoryId') return h(labelFor('categories',value));
  return h(value||'—');
}
function drawEntityTable(id) {
  const c=entityConfigs[id],query=searchText(document.getElementById('entity-search')?.value?.trim());
  const records=(state.cache[id]||[]).filter(x=>!query||Object.values(x).some(v=>searchText(v).includes(query)));
  const target=document.getElementById('entity-list');if(!target)return;
  target.innerHTML=records.length?`<div class="table-scroll"><table class="data-table"><thead><tr>${c.columns.map(x=>`<th>${x[1]}</th>`).join('')}<th>إجراء</th></tr></thead><tbody>${records.map((r,i)=>`<tr>${c.columns.map(([key])=>`<td>${key==='name'?`<span class="entity-name"><span class="entity-icon">${icons[id]}</span>${h(r.name)}</span>`:valueCell(r,key)}</td>`).join('')}<td><button class="table-link" data-edit="${i}">تعديل</button>${id==='products'?`<button class="table-link" data-variants="${h(r.id)}">النسخ</button>`:id==='attributes'?`<button class="table-link" data-values="${h(r.id)}">القيم</button>`:''}<button class="table-link" data-delete="${i}">حذف</button></td></tr>`).join('')}</tbody></table></div>`:empty(query?'لا توجد نتائج مطابقة':'لا توجد بيانات بعد',query?'جرّبي كلمة بحث أخرى.':'ابدئي بإضافة أول سجل من الزر بالأعلى.',icons[id]);
  target.querySelectorAll('[data-edit]').forEach(b=>b.onclick=()=>showEntityForm(id,records[+b.dataset.edit]));
  target.querySelectorAll('[data-delete]').forEach(b=>b.onclick=()=>deleteEntity(id,records[+b.dataset.delete]));
  target.querySelectorAll('[data-variants]').forEach(b=>{state.variantProduct=Number(b.dataset.variants);location.hash='variants';});
  target.querySelectorAll('[data-values]').forEach(b=>showValues(b.dataset.values));
}
function fieldHtml(field,record) {
  const [key,label,type,required]=field,val=record?.[key];
  if (type==='checkbox') return `<label class="field check-field"><input name="${key}" type="checkbox" ${val===false?'':'checked'}><span>${label}</span></label>`;
  if (['brands','categories','companies'].includes(type)) {
    const options=(state.cache[type]||[]).filter(x=>key!=='parentCategoryId'||x.id!==record?.id);
    return `<label class="field"><span>${label}</span><select name="${key}" ${required?'required':''}><option value="">${required?'اختاري':'بدون'}</option>${options.map(x=>`<option value="${h(x.id)}" ${String(x.id)===String(val)?'selected':''}>${h(x.name)}</option>`).join('')}</select></label>`;
  }
  return `<label class="field"><span>${label}</span><input name="${key}" type="${type}" value="${h(val||'')}" ${required?'required':''}></label>`;
}
function showEntityForm(id,record=null) {
  const c=entityConfigs[id],target=document.getElementById('entity-form-area');
  const singular={companies:'شركة',brands:'براند',categories:'تصنيف',products:'منتج',attributes:'اختيار'}[id];
  target.innerHTML=`<form id="entity-form" class="card form-panel"><h2>${record?'تعديل':'إضافة'} ${singular}</h2><div class="form-grid">${c.fields.map(f=>fieldHtml(f,record)).join('')}</div><p class="form-error" id="entity-error" hidden></p><div class="form-actions"><button class="primary-button" type="submit">${record?'حفظ التغييرات':'إضافة'}</button><button class="secondary-button" type="button" id="cancel-entity">إلغاء</button></div></form>`;
  document.getElementById('cancel-entity').onclick=()=>target.innerHTML='';
  document.getElementById('entity-form').onsubmit=async event=>{
    event.preventDefault();const form=event.currentTarget;const data={};
    for(const [key,,type] of c.fields) {
      const input=form.elements.namedItem(key);
      data[key]=type==='checkbox'?input.checked:['brands','categories','companies'].includes(type)?(input.value?Number(input.value):null):(input.value.trim()||null);
    }
    try {if(!state.token){const rows=state.cache[id]||[];if(record)Object.assign(rows.find(x=>x.id===record.id),data);else rows.push({id:id==='attributes'?crypto.randomUUID():Math.max(0,...rows.map(x=>x.id))+1,...data});target.innerHTML='';toast('تم الحفظ في المعاينة فقط');await renderEntity(id);return;}await api(c.path+(record?`/${record.id}`:''),{method:record?'PUT':'POST',body:JSON.stringify(data)});target.innerHTML='';delete state.cache[id];toast('تم حفظ البيانات');await renderEntity(id);}
    catch(error){const el=document.getElementById('entity-error');el.textContent=errorMessage(error);el.hidden=false;}
  };
  target.scrollIntoView({behavior:'smooth',block:'start'});
}
async function deleteEntity(id,record) {
  if (!confirm(`هل تريدين حذف «${record.name}»؟ قد تمنع العلاقات المرتبطة حذفه.`))return;
  if(!state.token){state.cache[id]=(state.cache[id]||[]).filter(x=>x.id!==record.id);toast('تم الحذف من المعاينة فقط');await renderEntity(id);return;}
  try{await api(entityConfigs[id].path+`/${record.id}`,{method:'DELETE'});delete state.cache[id];toast('تم حذف السجل');await renderEntity(id);}
  catch(error){toast(errorMessage(error));}
}
async function showValues(attributeId) {
  state.selectedAttribute=attributeId;const target=document.getElementById('entity-extra');
  const attribute=(state.cache.attributes||[]).find(x=>x.id===attributeId);
  target.innerHTML=`<div class="card form-panel"><div class="section-title"><h2>قيم الاختيار: ${h(attribute?.name)}</h2><button class="secondary-button" id="close-values">إغلاق</button></div><div id="value-list">جارٍ التحميل...</div><form id="value-form" class="form-grid" style="margin-top:15px"><label class="field"><span>قيمة جديدة</span><input name="value" required maxlength="150" placeholder="مثل: أسود"></label><label class="field"><span>ترتيب الظهور</span><input name="sortOrder" type="number" value="0" min="0"></label><div class="form-actions"><button class="primary-button">إضافة القيمة</button></div></form></div>${contractPanel('/api/attributes/{attributeId}/values','POST',{value:'أسود',sortOrder:1})}`;
  document.getElementById('close-values').onclick=()=>target.innerHTML='';
  const refresh=async()=>{try{const values=state.token?await api(`/api/attributes/${attributeId}/values`):(demoValues[attributeId]||[]);document.getElementById('value-list').innerHTML=values.length?`<div class="subtabs">${values.map(v=>`<button type="button" data-value-id="${h(v.id)}">${h(v.value)} ×</button>`).join('')}</div>`:empty('لا توجد قيم','أضيفي أول قيمة لهذا الاختيار.');document.querySelectorAll('[data-value-id]').forEach(b=>b.onclick=async()=>{if(!confirm('حذف هذه القيمة؟'))return;try{if(state.token)await api(`/api/attributes/${attributeId}/values/${b.dataset.valueId}`,{method:'DELETE'});else demoValues[attributeId]=(demoValues[attributeId]||[]).filter(v=>v.id!==b.dataset.valueId);toast('تم حذف القيمة');await refresh();}catch(e){toast(errorMessage(e));}});}catch(e){toast(errorMessage(e));}};
  document.getElementById('value-form').onsubmit=async e=>{e.preventDefault();const form=e.currentTarget;try{const payload={value:form.elements.namedItem('value').value,sortOrder:Number(form.elements.namedItem('sortOrder').value)};if(state.token)await api(`/api/attributes/${attributeId}/values`,{method:'POST',body:JSON.stringify(payload)});else (demoValues[attributeId]??=[]).push({id:crypto.randomUUID(),...payload});form.reset();toast('تمت إضافة القيمة');await refresh();}catch(error){toast(errorMessage(error));}};
  await refresh();target.scrollIntoView({behavior:'smooth',block:'start'});
}

async function renderVariants() {
  main.innerHTML=heading('إدارة الكتالوج','نسخ المنتجات','لكل نسخة رمز وسعر ومخزون واختياراتها الخاصة. المنتج البسيط يحتاج نسخة واحدة بلا اختيارات.',`<button class="primary-button" id="add-variant">＋ إضافة نسخة</button>`)+
    `<div class="status-line ${state.token?'live':''}">${state.token?'بيانات مباشرة من الـ API':'وضع المعاينة · بيانات وتجربة محلية'}</div><div id="variant-examples"></div><div id="variant-form-area"></div><div class="toolbar"><label class="field inline-select"><span>المنتج</span><select id="variant-product"><option>جارٍ التحميل...</option></select></label><button class="secondary-button" id="refresh-variants">↻ تحديث</button></div><div id="variant-list" class="card table-card">${empty('اختاري المنتج','ستظهر النسخ هنا بعد تحميل البيانات.')}</div>${contractPanel('/api/products/{productId}/variants','POST',{sku:'AURA-BLK',barcode:null,price:1299,stockQuantity:12,isActive:true,attributeValueIds:['aaaaaaaa-aaaa-4aaa-8aaa-aaaaaaaaaaaa']},demoVariants[1][0])}`;
  document.getElementById('add-variant').onclick=()=>showVariantForm();
  document.getElementById('refresh-variants').onclick=()=>{if(state.variantProduct) drawVariants(true);};
  try {const products=await load('products');const select=document.getElementById('variant-product');select.innerHTML=`<option value="">اختاري منتجًا</option>${products.map(p=>`<option value="${p.id}">${h(p.name)}</option>`).join('')}`;if(!state.token){const examples=products.filter(p=>(demoVariants[p.id]||[]).length);document.getElementById('variant-examples').innerHTML=`<div class="variant-examples"><strong>أمثلة نسخ جاهزة</strong>${examples.map(p=>`<button type="button" data-demo-product="${p.id}">${h(p.name)} <small>${demoVariants[p.id].length} نسخة</small></button>`).join('')}</div>`;document.querySelectorAll('[data-demo-product]').forEach(button=>button.onclick=()=>{state.variantProduct=Number(button.dataset.demoProduct);select.value=String(state.variantProduct);drawVariants();});}if(!state.token&&!state.variantProduct&&products.length)state.variantProduct=products[0].id;if(state.variantProduct)select.value=String(state.variantProduct);select.onchange=()=>{state.variantProduct=Number(select.value)||null;drawVariants();};if(state.variantProduct)drawVariants();}
  catch(error){toast(errorMessage(error));}
}
async function drawVariants(force=false) {
  const target=document.getElementById('variant-list');if(!target)return;
  if(!state.variantProduct){target.innerHTML=empty('اختاري منتجًا','النسخ تظهر لكل منتج على حدة.');return;}
  target.innerHTML=empty('جارٍ تحميل النسخ','يرجى الانتظار قليلًا');
  try {const rows=state.token?await api(`/api/products/${state.variantProduct}/variants`):(demoVariants[state.variantProduct]||[]);
    const productName=(state.cache.products||[]).find(p=>p.id===state.variantProduct)?.name||'المنتج المختار';
    target.innerHTML=rows.length?`<div class="variant-list-title">نسخ ${h(productName)} · ${rows.length}</div><div class="table-scroll"><table class="data-table"><thead><tr><th>رمز النسخة</th><th>الاختيارات</th><th>السعر</th><th>المخزون</th><th>الحالة</th><th>إجراء</th></tr></thead><tbody>${rows.map((r,i)=>`<tr><td><span class="entity-name"><span class="entity-icon">▤</span>${h(r.sku)}</span></td><td>${r.options.length?r.options.map(o=>`${h(o.attributeName)}: ${h(o.value)}`).join(' · '):'نسخة بسيطة'}</td><td>${h(r.price)}</td><td>${h(r.stockQuantity)}</td><td><span class="tag ${r.isActive?'':'off'}">${r.isActive?'نشطة':'معطلة'}</span></td><td><button class="table-link" data-edit-variant="${i}">تعديل</button><button class="table-link" data-delete-variant="${i}">حذف</button></td></tr>`).join('')}</tbody></table></div>`:`<div class="empty-state"><div class="empty-illustration">▤</div><h3>لا توجد نسخ للمنتج «${h(productName)}»</h3><p>المنتج الجديد يبدأ بلا نسخ. أضيفي نسخة لتحديد السعر والمخزون والاختيارات.</p><button class="primary-button" type="button" id="add-first-variant">＋ إضافة أول نسخة</button></div>`;
    document.getElementById('add-first-variant')?.addEventListener('click',()=>showVariantForm());
    target.querySelectorAll('[data-edit-variant]').forEach(b=>b.onclick=()=>showVariantForm(rows[+b.dataset.editVariant]));
    target.querySelectorAll('[data-delete-variant]').forEach(b=>b.onclick=async()=>{const r=rows[+b.dataset.deleteVariant];if(!confirm(`حذف النسخة ${r.sku}؟`))return;try{if(state.token)await api(`/api/products/${state.variantProduct}/variants/${r.id}`,{method:'DELETE'});else demoVariants[state.variantProduct]=rows.filter(x=>x.id!==r.id);toast('تم حذف النسخة');drawVariants(true);}catch(e){toast(errorMessage(e));}});
  } catch(error){target.innerHTML=empty('تعذر تحميل النسخ',h(errorMessage(error)),'!');}
}
async function showVariantForm(record=null) {
  const target=document.getElementById('variant-form-area');target.innerHTML=empty('جارٍ تجهيز الاختيارات','يرجى الانتظار');
  try {
    const [products,attributes]=await Promise.all([load('products'),load('attributes')]);
    if(!products.length){target.innerHTML=empty('لا توجد منتجات','أضيفي المنتج الأساسي أولًا ثم أنشئي نسخته.');return;}
    const selectedProductId=record?.productId??state.variantProduct??products[0].id;
    const active=attributes.filter(a=>a.isActive);
    const values=await Promise.all(active.map(a=>state.token?api(`/api/attributes/${a.id}/values`):(demoValues[a.id]||[])));
    target.innerHTML=`<form id="variant-form" class="card form-panel"><h2>${record?'تعديل النسخة':'إضافة نسخة جديدة'}</h2><div class="form-grid"><label class="field"><span>المنتج التابع له النسخة</span><select name="productId" required ${record?'disabled':''}>${products.map(p=>`<option value="${h(p.id)}" ${p.id===selectedProductId?'selected':''}>${h(p.name)}</option>`).join('')}</select></label><label class="field"><span>رمز النسخة</span><input name="sku" value="${h(record?.sku||'')}" maxlength="100" required></label><label class="field"><span>الباركود، اختياري</span><input name="barcode" value="${h(record?.barcode||'')}" maxlength="100"></label><label class="field"><span>السعر</span><input name="price" type="number" min="0" step="0.01" value="${h(record?.price??'')}" required></label><label class="field"><span>الكمية بالمخزون</span><input name="stockQuantity" type="number" min="0" step="1" value="${h(record?.stockQuantity??0)}" required></label>${active.map((a,i)=>`<label class="field"><span>${h(a.displayName||a.name)}</span><select name="option-${h(a.id)}"><option value="">بدون اختيار</option>${values[i].map(v=>`<option value="${h(v.id)}" ${record?.options.some(o=>o.valueId===v.id)?'selected':''}>${h(v.value)}</option>`).join('')}</select></label>`).join('')}<label class="field check-field"><input name="isActive" type="checkbox" ${record?.isActive===false?'':'checked'}><span>نسخة نشطة</span></label></div><p class="form-error" id="variant-error" hidden></p><div class="form-actions"><button class="primary-button">${record?'حفظ التعديلات':'إضافة النسخة'}</button><button class="secondary-button" type="button" id="cancel-variant">إلغاء</button></div></form>`;
    document.getElementById('cancel-variant').onclick=()=>target.innerHTML='';
    document.getElementById('variant-form').onsubmit=async e=>{e.preventDefault();const form=e.currentTarget;const productId=record?.productId??Number(form.elements.namedItem('productId').value);const attributeValueIds=active.map(a=>form.elements.namedItem(`option-${a.id}`).value).filter(Boolean);const payload={sku:form.sku.value.trim(),barcode:form.barcode.value.trim()||null,price:Number(form.price.value),stockQuantity:Number(form.stockQuantity.value),isActive:form.isActive.checked,attributeValueIds};try{if(state.token)await api(`/api/products/${productId}/variants${record?`/${record.id}`:''}`,{method:record?'PUT':'POST',body:JSON.stringify(payload)});else{const rows=demoVariants[productId]??=[];const options=attributeValueIds.map(valueId=>{const attribute=active.find(a=>(demoValues[a.id]||[]).some(v=>v.id===valueId));const value=(demoValues[attribute?.id]||[]).find(v=>v.id===valueId);return {attributeId:attribute?.id,attributeName:attribute?.displayName||attribute?.name||'',value:value?.value||'',valueId};});const item={id:record?.id||crypto.randomUUID(),productId,options,sku:payload.sku,barcode:payload.barcode,price:payload.price,stockQuantity:payload.stockQuantity,isActive:payload.isActive};if(record)Object.assign(rows.find(x=>x.id===record.id),item);else rows.push(item);}state.variantProduct=productId;const listSelect=document.getElementById('variant-product');if(listSelect)listSelect.value=String(productId);target.innerHTML='';toast(state.token?'تم حفظ النسخة':'تم الحفظ في المعاينة فقط');drawVariants(true);}catch(error){const el=document.getElementById('variant-error');el.textContent=errorMessage(error);el.hidden=false;}};
    target.scrollIntoView({behavior:'smooth',block:'start'});
  } catch(error){target.innerHTML=empty('تعذر تجهيز النموذج',h(errorMessage(error)),'!');}
}

async function renderRoles() {
  main.innerHTML=heading('إدارة الحسابات','الأدوار والصلاحيات','الـ API يدعم الأدوار وإسنادها للمستخدمين. هذه الصفحة تعرض الأدوار الحالية وتوضح صلاحية الإدارة.')+
    `<div class="status-line ${state.token?'live':''}">${state.token?'متصل بالـ API':'وضع المعاينة · أدوار تجريبية'}</div><div id="roles-list" class="card table-card">${empty('جارٍ تحميل الأدوار','يرجى الانتظار')}</div><div class="info-grid"><div class="card info-tile"><div class="info-icon">♙</div><strong>مسؤول</strong><p>يدير الكتالوج والأدوار. التحقق من الصلاحية يحدث عند كل طلب.</p></div><div class="card info-tile"><div class="info-icon">◈</div><strong>عميل</strong><p>يسجل من المسار العام، ثم يتصفح ويشتري عند اكتمال مسارات العميل.</p></div><div class="card info-tile"><div class="info-icon">◇</div><strong>إسناد الأدوار</strong><p>الـ API يدعمه. واجهة اختيار المستخدمين تحتاج صفحة إدارة مستخدمين مستقلة.</p></div></div>${contractPanel('/api/roles','GET',demoCatalog.roles)}`;
  try{const rows=await load('roles');document.getElementById('roles-list').innerHTML=rows.length?`<div class="table-scroll"><table class="data-table"><thead><tr><th>الدور</th><th>المعرّف</th></tr></thead><tbody>${rows.map(r=>`<tr><td><span class="entity-name"><span class="entity-icon">♙</span>${h(r.name)}</span></td><td>${h(r.id)}</td></tr>`).join('')}</tbody></table></div>`:empty('لا توجد أدوار','تحققي من إعداد قاعدة البيانات.');}catch(error){toast(errorMessage(error));}
}

const planned = {
  images:{title:'صور المنتجات',eyebrow:'صفحة إدارة قادمة',description:'إضافة صور عامة للمنتج وصور مخصصة لنسخة بعينها.',items:[['معرض صور المنتج','الصورة الرئيسية وترتيب الصور العامة.'],['صور النسخة','اختيار النسخة وربط صورها بها.'],['رفع أو ربط الصور','ينتظر تحديد طريقة التخزين ومسار الرفع في الـ API.']]},
  publishing:{title:'نشر المنتجات',eyebrow:'صفحة إدارة قادمة',description:'مراجعة جاهزية المنتج قبل ظهوره للعملاء.',items:[['فحص الجاهزية','نسخة واحدة على الأقل، سعر، مخزون، وصور حسب القرار التجاري.'],['نشر أو إلغاء النشر','زر واضح لا يظهر قبل إضافة قواعد النشر إلى الـ API.'],['المعاينة العامة','توضح كيف سيرى العميل المنتج بعد النشر.']]},
  'orders-admin':{title:'إدارة الطلبات',eyebrow:'صفحة إدارة قادمة',description:'متابعة الطلبات بعد تنفيذ السلة وإتمام الشراء.',items:[['جدول الطلبات','رقم الطلب، العميل، التاريخ، الإجمالي والحالة.'],['تفاصيل الطلب','المنتجات والأسعار المحفوظة وقت الشراء والعنوان.'],['تحديث الحالة','من قيد الانتظار حتى التسليم أو الإلغاء وفق القواعد.']]},
  storefront:{title:'تصفح المنتجات',eyebrow:'واجهة العميل',description:'صفحة عرض الكتالوج العام، مع الفلترة والصفحات عند تنفيذ مسار العرض العام.',items:[['شريط البحث والتصنيفات','تصفح سريع حسب التصنيف والبراند.'],['بطاقات المنتجات','الصورة والاسم والسعر المتاح عند اكتمال النسخ والنشر.'],['الفلترة والصفحات','نتائج محدودة في كل طلب لدعم عدد طلبات أكبر.']],store:true},
  'product-details':{title:'تفاصيل المنتج',eyebrow:'واجهة العميل',description:'كل المعلومات التي يحتاجها العميل قبل اختيار النسخة.',items:[['معرض الصور','صور المنتج والصور المرتبطة بالنسخة المختارة.'],['اختيار النسخة','لون أو مقاس أو مساحة مع السعر والمخزون المقابل.'],['إضافة إلى السلة','يرسل معرّف النسخة والكمية، وليس معرّف المنتج وحده.']],store:true},
  cart:{title:'سلة التسوق',eyebrow:'واجهة العميل',description:'مراجعة النسخ المختارة والكميات قبل إتمام الطلب.',items:[['عناصر السلة','المنتج والنسخة والكمية والسعر الحالي.'],['تغيير الكمية','تحديث العنصر نفسه عند تكرار النسخة.'],['ملخص المبلغ','الإجمالي قبل الانتقال لاختيار العنوان.']],store:true},
  addresses:{title:'عناويني',eyebrow:'واجهة العميل',description:'إدارة العناوين المحفوظة واختيار واحد منها للطلب.',items:[['قائمة العناوين','العنوان الافتراضي وبقية العناوين.'],['إضافة وتعديل','بيانات الاستلام والتواصل.'],['اختيار العنوان','يتم التأكد أن العنوان يخص العميل الحالي.']]},
  checkout:{title:'إتمام الطلب',eyebrow:'واجهة العميل',description:'المراجعة النهائية قبل إنشاء الطلب.',items:[['ملخص السلة','النسخ والكميات والأسعار.'],['عنوان الاستلام','اختيار عنوان محفوظ ثم حفظ نسخة منه في الطلب.'],['الدفع عند الاستلام','طريقة الدفع في المرحلة الأولى. يتم التحقق من المخزون قبل التأكيد.']]},
  'my-orders':{title:'طلباتي',eyebrow:'واجهة العميل',description:'متابعة الطلبات السابقة والحالية.',items:[['قائمة الطلبات','الرقم والتاريخ والإجمالي والحالة.'],['تفاصيل طلب','المنتجات والأسعار والعنوان كما كانت وقت الشراء.'],['حالة الدفع','توضيح الدفع عند الاستلام وحالة السداد.']]}
};
const plannedNeeds={
  images:['معرّف المنتج أو النسخة','رابط الصورة أو الملف','الصورة الرئيسية','ترتيب العرض'],
  publishing:['معرّف المنتج','حالة النشر','نتيجة فحص الجاهزية'],
  'orders-admin':['رقم الطلب','العميل','التاريخ','العناصر','الإجمالي','الحالة'],
  storefront:['نص البحث','التصنيف','البراند','السعر','رقم الصفحة','حجم الصفحة','المنتجات المتاحة'],
  'product-details':['معرّف المنتج','الاسم والوصف','الصور','النسخ والاختيارات','السعر والمخزون لكل نسخة'],
  cart:['معرّف النسخة','الكمية','السعر الحالي','إجمالي السلة'],
  addresses:['اسم المستلم','الهاتف','المدينة','تفاصيل العنوان','العنوان الافتراضي'],
  checkout:['نسخ المنتجات والكميات','معرّف العنوان','طريقة الدفع','الإجمالي النهائي'],
  'my-orders':['رقم الطلب','التاريخ','الحالة','النسخ والأسعار المحفوظة','عنوان الطلب المحفوظ']
};
function plannedContract(id) {
  return `<div class="card contract-panel"><h2>البيانات المطلوبة من الـ API</h2><p>تصور للحقول اللازمة لهذه الصفحة؛ المسار الخلفي لم ينفذ بعد.</p><div class="contract-fields">${(plannedNeeds[id]||[]).map(field=>`<span>${h(field)}</span>`).join('')}</div></div>`;
}
const demoProducts=[
  {name:'سماعة لاسلكية أورا',category:'إلكترونيات',brand:'أورا',price:1299,icon:'♫',art:'purple'},
  {name:'تيشيرت قطن أساسي',category:'ملابس',brand:'نوفا',price:449,icon:'✦',art:'peach'},
  {name:'ماكينة قهوة صغيرة',category:'منزل',brand:'بيلا',price:2390,icon:'☕',art:'mint'},
  {name:'حقيبة يومية',category:'ملابس',brand:'نوفا',price:875,icon:'▣',art:'sand'}
];
const money=value=>new Intl.NumberFormat('ar-EG').format(value)+' ج.م';
function demoPreview(id) {
  const shell=content=>'<div class="store-preview"><div class="store-header"><span>${h(page(id).label)}</span><small>بيانات تجريبية</small></div>'+content+'</div>';
  if(id==='storefront') return shell('<div class="store-banner"><strong>اختاري ما يناسبك من منتجاتنا</strong></div><div class="store-pills"><span>الكل</span><span>إلكترونيات</span><span>ملابس</span><span>منزل</span></div><div class="demo-products">'+demoProducts.map(p=>'<a class="demo-product" href="#product-details"><div class="demo-product-art art-'+p.art+'">'+p.icon+'</div><small>'+p.category+' · '+p.brand+'</small><strong>'+p.name+'</strong><b>'+money(p.price)+'</b><span>عرض التفاصيل ←</span></a>').join('')+'</div><p class="demo-footnote">الفلترة الفعلية تنتظر مسار المنتجات العام.</p>');
  if(id==='product-details'){const p=demoProducts[0];return shell('<div class="product-detail-preview"><div class="demo-detail-art art-'+p.art+'">'+p.icon+'</div><div class="preview-info"><small>'+p.brand+' / '+p.category+'</small><h3>'+p.name+'</h3><p>سماعة لاسلكية بصوت واضح وبطارية تدوم طوال اليوم. وصف تجريبي لشكل صفحة المنتج.</p><div class="store-pills"><span>أسود</span><span>أبيض</span></div><div class="demo-price">'+money(p.price)+'</div><small>النسخة: أسود · المخزون التجريبي: ١٢ قطعة</small><a class="preview-button" href="#cart">شاهدي شكل السلة ←</a></div></div>');}
  if(id==='cart') return shell('<div class="preview-stack">'+demoProducts.slice(0,2).map((p,i)=>'<div class="preview-list-row"><div class="small-placeholder demo-mini-art art-'+p.art+'">'+p.icon+'</div><div><strong>'+p.name+'</strong><small>'+(i?'المقاس: متوسط':'اللون: أسود')+' · الكمية: ١</small></div><b>'+money(p.price)+'</b></div>').join('')+'<div class="preview-total"><span>الإجمالي التجريبي</span><b>'+money(demoProducts[0].price+demoProducts[1].price)+'</b></div><a class="preview-button" href="#addresses">المتابعة إلى العنوان ←</a></div>');
  if(id==='addresses') return shell('<div class="preview-stack"><div class="preview-outline"><b>⌖ المنزل · العنوان الافتراضي</b><p>سارة أحمد · القاهرة، مدينة نصر، شارع النصر، مبنى ١٢ · ٠١٠٠٠٠٠٠٠٠٠</p></div><div class="preview-outline muted"><b>＋ إضافة عنوان جديد</b><p>سيصبح متاحًا عند تنفيذ إدارة العناوين.</p></div><a class="preview-button" href="#checkout">شاهدي مراجعة الطلب ←</a></div>');
  if(id==='checkout') return shell('<div class="flow-strip"><span>السلة</span><b>←</b><span>العنوان</span><b>←</b><span>التأكيد</span></div><div class="preview-stack"><div class="preview-outline"><b>ملخص الطلب · قطعتان</b><p>'+demoProducts[0].name+' + '+demoProducts[1].name+'</p><p>الإجمالي التجريبي: '+money(demoProducts[0].price+demoProducts[1].price)+'</p></div><div class="preview-outline"><b>عنوان الاستلام</b><p>سارة أحمد · القاهرة، مدينة نصر</p></div><div class="preview-outline"><b>الدفع عند الاستلام</b><p>طريقة الدفع المخطط لها في المرحلة الأولى.</p></div><span class="preview-button">تأكيد الطلب · غير مفعّل في المعاينة</span></div>');
  if(id==='my-orders'||id==='orders-admin') return shell('<div class="preview-stack"><div class="preview-list-row"><span class="small-placeholder order">▤</span><div><strong>طلب تجريبي #١٠٢٤</strong><small>٩ نوفمبر ٢٠٢٦ · قيد التجهيز</small></div><b>'+money(demoProducts[0].price+demoProducts[1].price)+'</b></div><div class="preview-list-row"><span class="small-placeholder order">▤</span><div><strong>طلب تجريبي #١٠١٨</strong><small>٢ نوفمبر ٢٠٢٦ · تم التسليم</small></div><b>'+money(demoProducts[2].price)+'</b></div></div>');
  return null;
}
function previewFor(id,x) {
  const demo=demoPreview(id);if(demo)return demo;
  const head=`<div class="store-header"><span>${x.title}</span><small>معاينة بنية الصفحة</small></div>`;
  const skeleton=`<span class="skeleton-line"></span><span class="skeleton-line short"></span>`;
  const shell=body=>`<div class="store-preview">${head}${body}</div>`;
  if(id==='storefront') return shell(`<div class="store-banner"><strong>منتجاتك المفضلة في مكان واحد</strong></div><div class="store-pills"><span>الكل</span><span>إلكترونيات</span><span>ملابس</span></div><div class="product-placeholders">${[1,2,3].map(()=>`<div class="product-placeholder"><i></i>${skeleton}</div>`).join('')}</div>`);
  if(id==='product-details') return shell(`<div class="product-detail-preview"><div class="large-placeholder"></div><div class="preview-info">${skeleton}<div class="store-pills"><span>لون</span><span>مقاس</span></div>${skeleton}<span class="preview-button">اختاري نسخة لإضافتها للسلة</span></div></div>`);
  if(id==='cart') return shell(`<div class="preview-stack">${[1,2].map(()=>`<div class="preview-list-row"><div class="small-placeholder"></div><div>${skeleton}<small>النسخة والكمية</small></div><b>—</b></div>`).join('')}<div class="preview-total"><span>الإجمالي</span><b>يظهر بعد اختيار المنتجات</b></div><span class="preview-button">المتابعة إلى العنوان</span></div>`);
  if(id==='addresses') return shell(`<div class="preview-stack"><div class="preview-outline"><b>⌖ العنوان الافتراضي</b><p>اسم المستلم · الهاتف · تفاصيل العنوان</p></div><div class="preview-outline muted"><b>＋ إضافة عنوان جديد</b><p>يمكن حفظ أكثر من عنوان للعميل.</p></div></div>`);
  if(id==='checkout') return shell(`<div class="flow-strip"><span>السلة</span><b>←</b><span>العنوان</span><b>←</b><span>التأكيد</span></div><div class="preview-stack"><div class="preview-outline"><b>ملخص الطلب</b><p>النسخ والكميات والسعر النهائي</p></div><div class="preview-outline"><b>عنوان الاستلام</b><p>عنوان محفوظ يخص العميل الحالي</p></div><div class="preview-outline"><b>الدفع عند الاستلام</b><p>مع التحقق من المخزون قبل إنشاء الطلب</p></div><span class="preview-button">تأكيد الطلب</span></div>`);
  if(id==='my-orders'||id==='orders-admin') return shell(`<div class="preview-stack">${[1,2,3].map(()=>`<div class="preview-list-row"><span class="small-placeholder order">▤</span><div>${skeleton}<small>تاريخ الطلب · الحالة</small></div><b>—</b></div>`).join('')}</div>`);
  if(id==='images') return shell(`<div class="product-placeholders image-preview">${[1,2,3].map((_,i)=>`<div class="product-placeholder"><i></i><small>${i===0?'الصورة الرئيسية':'صورة إضافية'}</small></div>`).join('')}</div><span class="preview-button">إضافة صورة</span>`);
  if(id==='publishing') return shell(`<div class="preview-stack">${['بيانات المنتج','نسخة بسعر ومخزون','صور المنتج'].map(label=>`<div class="preview-check"><span>○</span>${label}</div>`).join('')}<span class="preview-button">نشر المنتج بعد استيفاء الشروط</span></div>`);
  return shell(`<div class="flow-strip">${x.items.map((item,i)=>`<span>${item[0]}</span>${i<x.items.length-1?'<b>←</b>':''}`).join('')}</div>`);
}
function renderPlanned(id) {
  const x=planned[id];if(!x)return;
  main.innerHTML=heading(x.eyebrow,x.title,x.description,`<span class="tag planned">الواجهة مصممة · المسار الخلفي غير مكتمل</span>`)+
    `<div class="notice"><strong>بيانات تجريبية للمعاينة فقط</strong>المنتجات والأسعار والطلبات والعنوان أمثلة شكلية، وليست محفوظة في قاعدة البيانات. الشراء والحفظ ينتظران تنفيذ مسارات الـ API.</div><div class="page-layout" style="margin-top:20px"><section class="card section-card"><div class="section-title"><h2>محتوى الصفحة</h2>${statusTag(false)}</div><div class="planned-list">${x.items.map((item,i)=>`<div class="planned-row"><span class="step-num">${i+1}</span><span><b>${item[0]}</b><small>${item[1]}</small></span></div>`).join('')}</div></section><section class="preview-frame">${previewFor(id,x)}</section></div>${plannedContract(id)}`;
}

function renderAccount() {
  main.innerHTML=heading('الحساب','الدخول والتسجيل','الدخول بالإيميل وكلمة المرور يعمل الآن. إعادة تعيين كلمة المرور تحتاج مسارًا لإرسال رسالة التحقق.')+
    `<div class="notice"><strong>حساب تجريبي للمعاينة</strong>سارة أحمد · sara@example.com · عميل. هذه ليست بيانات دخول حقيقية، ولا يلزم فتح نموذج الدخول لتصفح الصفحات.</div><div class="info-grid"><div class="card info-tile"><div class="info-icon">↪</div><strong>تسجيل الدخول</strong><p>الإيميل وكلمة المرور؛ يرجع توكن دخول مؤقت.</p><button class="secondary-button" id="account-login" style="margin-top:13px">تجربة ربط API الحقيقي</button></div><div class="card info-tile"><div class="info-icon">＋</div><strong>إنشاء حساب عميل</strong><p>العميل الجديد يأخذ دور العميل تلقائيًا.</p><button class="secondary-button" id="account-register" style="margin-top:13px">عرض نموذج التسجيل</button></div><div class="card info-tile"><div class="info-icon">◇</div><strong>نسيت كلمة المرور؟</strong><p>نموذج إرسال رابط التعيين يظهر بعد تجهيز خدمة البريد والـ API.</p><span class="tag planned" style="margin-top:13px">بانتظار التنفيذ</span></div></div><div id="register-area"></div>${contractPanel('/api/auth/login','POST',{email:'sara@example.com',password:'كلمة مرور يحددها المستخدم'})}`;
  document.getElementById('account-login').onclick=()=>authDialog.showModal();
  document.getElementById('account-register').onclick=()=>{
    document.getElementById('register-area').innerHTML=`<form id="register-form" class="card form-panel"><h2>إنشاء حساب عميل</h2><div class="form-grid"><label class="field"><span>الاسم الكامل</span><input name="fullName" required maxlength="150"></label><label class="field"><span>الإيميل</span><input name="email" type="email" required></label><label class="field"><span>كلمة المرور</span><input name="password" type="password" minlength="8" required></label><label class="field"><span>تأكيد كلمة المرور</span><input name="confirmPassword" type="password" minlength="8" required></label></div><p class="form-error" id="register-error" hidden></p><div class="form-actions"><button class="primary-button">إنشاء الحساب</button></div></form>`;
    const registerForm=document.getElementById('register-form');
    registerForm.querySelector('.form-actions').insertAdjacentHTML('beforeend','<button class="secondary-button" type="button" id="register-real">إنشاء حساب حقيقي عبر API</button>');
    document.getElementById('register-real').onclick=()=>{registerForm.dataset.real='true';registerForm.requestSubmit();};
    registerForm.onsubmit=async e=>{e.preventDefault();const f=e.currentTarget;if(f.dataset.real!=='true'){toast('تمت تجربة نموذج التسجيل فقط؛ لم يُنشأ حساب حقيقي.');document.getElementById('register-area').innerHTML='';return;}delete f.dataset.real;try{await api('/api/auth/register',{method:'POST',body:JSON.stringify({fullName:f.fullName.value,email:f.email.value,password:f.password.value,confirmPassword:f.confirmPassword.value})});toast('تم إنشاء الحساب. سجّلي الدخول الآن.');document.getElementById('register-area').innerHTML='';authDialog.showModal();}catch(error){const el=document.getElementById('register-error');el.textContent=errorMessage(error);el.hidden=false;}};
    document.getElementById('register-area').scrollIntoView({behavior:'smooth'});
  };
}

document.getElementById('account-button').onclick=()=>{if(state.token){if(confirm('تسجيل الخروج من هذه الصفحة؟')){state.token=null;state.refreshToken=null;state.user=null;state.cache={};toast('تم تسجيل الخروج');nav();render();}}else authDialog.showModal();};
document.getElementById('menu-button').onclick=()=>document.getElementById('sidebar').classList.toggle('open');
document.getElementById('auth-form').onsubmit=async e=>{e.preventDefault();const error=document.getElementById('auth-error');error.hidden=true;state.apiBase=document.getElementById('api-base').value.replace(/\/$/,'');try{const result=await api('/api/auth/login',{method:'POST',body:JSON.stringify({email:document.getElementById('login-email').value,password:document.getElementById('login-password').value})});state.token=result.accessToken;state.refreshToken=result.refreshToken;state.user=await api('/api/auth/me');if(!state.user.roles.includes('Admin')){state.token=null;state.refreshToken=null;throw new Error('هذا الحساب عميل. صفحات الإدارة تحتاج حساب مسؤول.');}state.cache={};authDialog.close();document.getElementById('login-password').value='';toast('تم ربط حساب المسؤول');nav();render();}catch(ex){error.textContent=errorMessage(ex);error.hidden=false;}};
window.addEventListener('hashchange',route);route();
