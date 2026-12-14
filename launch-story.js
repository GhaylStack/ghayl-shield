// An illustrated scenario, isolated from the application and its data.
(() => {
  const q = s => document.querySelector(s);
  const app = q('[data-walk]').dataset.walk;
  const ar = document.documentElement.lang === 'ar';
  const t = (a,b) => ar ? a : b;
  const num = v => new Intl.NumberFormat(ar?'ar-OM-u-nu-arab':'en-US').format(v);
  const omr = v => num(v) + t(' ر.ع.',' OMR');
  const icons = {
    calendar:'M3 5h18v16H3zM3 10h18M7 3v4M17 3v4M7 14h4M14 17h3',
    assign:'M3 4h10v4H3zM10 11h11v4H10zM4 18h10v3H4z',
    trend:'M3 4v16h18M6 15l5-5 4 2 6-8m-6 0h6v6',
    form:'M5 3h14v18H5zM9 8h6m-6 4h6m-6 4h3',
    route:'M5 4h4v4H5zM15 16h4v4h-4zM7 8v3q0 2 2 2h6q2 0 2 3M9 6h8v4m-3-3 3 3 3-3',
    check:'M21 12a9 9 0 1 1-4-7.5M8 11l4 4 9-10',
    mail:'M2 5h20v14H2zM2 5l10 9L22 5M8 12l-6 7M16 12l6 7',
    files:'M8 2h12v15H8zM4 7v15h12M11 7h6m-6 4h4',
    reply:'M10 4l-8 7 8 7v-4q8-1 11 6 0-12-11-12z',
    fields:'M3 4h4v4H3zM3 10h4v4H3zM3 16h4v4H3zM11 6h10M11 12h6M11 18h10',
    branch:'M7 3a2 2 0 1 0 .01 0M17 3a2 2 0 1 0 .01 0M7 17a2 2 0 1 0 .01 0M7 7v10M17 7q0 6-10 6',
    database:'M3 6c0-5 18-5 18 0s-18 5-18 0v12c0 5 18 5 18 0V6M3 12c0 5 18 5 18 0',
    filter:'M2 4h20l-8 9v6l-4 2v-8z',
    graph:'M3 21V11h4v10zM10 21V6h4v15zM17 21V2h4v19z',
    pin:'M12 22C8 17 4 13 4 10a8 8 0 0 1 16 0c0 3-4 7-8 12M12 7a3 3 0 1 0 .01 0',
    range:'M20 12a8 8 0 1 1-16 0 8 8 0 1 1 16 0M1 12h6m10 0h6M12 1v6m0 10v6',
    tag:'M3 3h10l9 9-10 10-9-9zM8 6a2 2 0 1 0 .01 0',
    laptop:'M4 5h16v12H4zM1 17h22l-2 3H3z',
    scan:'M3 9V3h6m6 0h6v6m0 6v6h-6m-6 0H3v-6M6 12h12M8 7v2m4-2v2m4-2v2',
    shield:'M12 2l9 4v6q0 6-9 10-9-4-9-10V6zM8 12l3 3 5-6',
    inspect:'M17 10a7 7 0 1 0-14 0 7 7 0 1 0 14 0M15 15l6 6M7 10l2 2 4-4'
  };
  const data = {
    projects:['calendar assign trend','BR-06','6 h','10 / 8 h','6 + 4 h',t('على الفريق تركيب الشبكة وتجهيز نقاط البيع في اليوم نفسه.|يتجاوز العمل المتاح يوم الخميس بساعتين.|انقل التجهيز إلى تقويم آخر وقارن النتيجة قبل اعتمادها.','Network and checkout tasks are scheduled.|Thursday is two hours over capacity.|Try another calendar before committing the plan.')],
    flow:['form route check','PO-4800','4,800 OMR','02 / 03','03 / 03',t('تدخل قيمة التجديد في طلب الشراء مع موعد الاستحقاق.|يُعرض الطلب للمراجع المخوّل وفق مسار الاعتماد.|يسجّل المسار القرار ويظهر للمشتريات ما انتهى إليه الطلب.','Submit the renewal amount and due date together.|The active approval step identifies the authorized reviewer.|The decision is recorded for purchasing to follow up.')],
    docs:['mail files reply','TND-27','IN-027','BOQ · V2','OUT-042',t('يُسجّل استفسار المورّد برقم وارد يمكن الرجوع إليه.|احتفظ بنسختي جدول الكميات مع مرجع كل نسخة.|اربط الردّ بالخطاب الوارد وبنسخة الجدول المرسلة.','The bidder’s question gets a traceable reference.|Both schedules retain their own revision numbers.|Link the reply to the letter and the schedule sent.')],
    studio:['fields form branch','REG-08','V1','V2 · 03','V1 / V2',t('يختار مقدّم الطلب نوع نشاطه مرة واحدة.|تظهر خانة رقم التصريح عند اختيار نشاط النقل.|تظل الردود السابقة مرتبطة بإصدارها الأصلي.','The supplier chooses its business activity once.|A permit field appears for transport companies.|Earlier submissions keep their original form version.')],
    insight:['database filter graph','Q2 · 2026','66,400 OMR','−6,400 OMR','60,000 OMR',t('يتضمّن كشف الفرعين صفقة معلّقة.|استبعد المسودة عند اختيار المبيعات المرحّلة.|يمكن للفريق تفسير الفرق بين الكشف والتقرير.','The branch sheet includes a pending deal.|Filter out the draft to see posted sales.|Explain the gap between the spreadsheet and the report.')],
    geo:['pin range check','WGS 84','03','2.5 km','01',t('ثلاث محطات ضخ على شبكة الإحداثيات.|محطتان ضمن النطاق، إحداهما مفحوصة.|تبقى زيارة واحدة ضمن النطاق المحدّد.','Three pumping stations on the coordinate grid.|Two sites are in range. One is already inspected.|One visit remains within the selected radius.')],
    assets:['laptop tag scan','LT-204','LT-204','BR-02','QR · 204',t('اربط الحاسوب بملصق تعريف واحد.|يظهر الفرع المستلم في آخر عملية تسليم.|قارن الموقع الفعلي بالموقع المسجّل أثناء الجرد.','A single tag identifies the laptop.|The handover records the receiving branch.|Compare the scanned location with the custody record.')],
    shield:['shield inspect check','AC-07','AC-07','V1 → V2','Q2 · 2026',t('لضابط مراجعة الصلاحيات مالك ومراجع مستقل.|أعاد المراجع الكشف السابق وطلب إصدار الربع الحالي.|تُغلق الملاحظة بعد فحص المرجع المحدّث وتسجيل القرار.','An owner and a separate reviewer share the control.|The reviewer returned an outdated list for correction.|The new reference is checked before closing the action.')]
  }[app];
  const consoleBox=q('.ls-stage');
  const buttons=[...consoleBox.querySelectorAll('button[data-step]')];
  const info=consoleBox.querySelector('output');
  const symbols=data[0].split(' ');
  const coords=ar?[[380,119],[240,69],[100,119]]:[[100,119],[240,69],[380,119]];
  const line=(x,y)=>'M'+(x-55)+' '+y+'l55-25 55 25-55 25Z';
  
  const route=coords.map(([x,y])=>x+','+(y+19)).join(' ');
  const diagram=consoleBox.querySelector('.ls-board');
  diagram.innerHTML='<svg viewBox="0 0 480 222" aria-hidden="true" width="480" height="222"><defs><pattern id="mesh" width="40" height="20" patternUnits="userSpaceOnUse"><path d="M0 10L20 0L40 10L20 20Z" fill="none" stroke="#a0f5fe" stroke-opacity=".12" stroke-width=".6"/></pattern></defs><path d="M15 133L240 23L465 133L240 216Z" fill="url(#mesh)" stroke="#84e3ed" stroke-opacity=".18"/><g fill="none" stroke-linecap="round"><polyline points="'+route+'" stroke="#447092" stroke-width="3"/><polyline class="ls-beam" points="'+route+'" stroke="#78f6ef" stroke-dasharray="4 8" stroke-width="2.5"/></g>'+
  coords.map(([x,y],i)=>'<g class="ls-node" style="--delay:'+(-.86*i)+'s"><path d="'+line(x,y+30)+'" fill="#092b45" stroke="currentColor" opacity=".6"/><path d="'+line(x,y+22)+'" stroke="currentColor" fill="#0e425b"/><path d="'+line(x,y+15)+'" stroke="currentColor" fill="#0c3951"/><g class="ls-float"><rect x="'+(x-28)+'" y="'+(y-45)+'" height="54" width="56" rx="13" fill="#0a283e" stroke="currentColor" stroke-width="1.6"/><g transform="translate('+(x-16)+','+(y-34)+') scale(1.34)"><path d="'+icons[symbols[i]]+'" fill="none" stroke="currentColor" stroke-linecap="round" stroke-linejoin="round" stroke-width="1.6"/></g></g><text x="'+x+'" y="'+(y+78)+'" fill="currentColor" text-anchor="middle" font-size="13" font-family="monospace" font-weight="bold" direction="ltr">'+data[2+i]+'</text></g>').join('')+'</svg>';
  const nodes=diagram.querySelectorAll('.ls-node');
  function stage(i){
    buttons.forEach((b,j)=>{b.setAttribute('aria-pressed',String(j===i));nodes[j].classList.toggle('lit',j===i)});
    info.textContent=data[5].split('|')[i];
  }
  buttons.forEach((b,i)=>{
    b.addEventListener('click',()=>stage(i));
    b.addEventListener('keydown',e=>{
      if(!['Home','End','ArrowLeft','ArrowRight'].includes(e.key))return;
      e.preventDefault();
      const next=e.key==='Home'?0:e.key==='End'?2:(i+((e.key==='ArrowRight')!==ar?1:2))%3;
      buttons[next].focus();stage(next)
    })
  });
  stage(1);
  document.querySelectorAll('#modules a.card').forEach((card,i)=>{
    const svg=card.querySelector('svg'); if(!svg||!symbols[i])return;
    svg.innerHTML='<path d="'+icons[symbols[i]]+'"/>';svg.setAttribute('viewBox','0 0 24 24')
  });
  q('[data-demo]').href='#case';
  q('.ls-code').textContent=data[1];
  const area=q('.ls-calculator'), controls=area.querySelector('.ls-fields'), result=area.querySelector('output');
  const pick=(name,values)=>[name,values.split('|')];
  const config={
    projects:[
      pick(t('فريق نقاط البيع','Checkout crew'),t('فريق الشبكة نفسه|فريق ثانٍ متاح','Same network crew|Available second crew')),
      pick(t('ساعات التجهيز','Setup time'),t('٤ ساعات|ساعتان|٦ ساعات','4 hours|2 hours|6 hours')),
      (a,b)=>{
        const setup=[4,2,6][b], load=6+(a?0:setup), over=Math.max(0,load-8);
        return [t('العبء على فريق الشبكة','Network crew workload'),num(load)+t(' من ٨ ساعات',' of 8 hours'),over?t('تجاوز السعة بمقدار '+num(over)+' س. انقل التجهيز أو غيّر موعده.','Over capacity by '+over+' h. Move setup to another crew or day.'):a?t('تتبقى ساعتان لفريق الشبكة. يحتاج الفريق الثاني إلى '+num(setup)+' س.','Two hours remain for networking. The second crew needs '+setup+' h.'):t('اكتمل توزيع الساعات دون تجاوز سعة الخميس.','Thursday is fully allocated with no excess hours.'),load/12]
      }],
    flow:[
      pick(t('صلاحية التفويض','Delegation'),t('سارية|منتهية','Active|Expired')),
      pick(t('من يراجع الطلب؟','Reviewer'),t('النائب|مسؤول المشتريات','Delegate|Purchasing manager')),
      (a,b)=>[t('طلب الصيانة','Renewal request'),omr(4800),a&&!b?t('انتهى التفويض. يبقى الطلب عند مسؤول المشتريات حتى يتخذ صاحب الصلاحية القرار.','Delegation expired. Purchasing retains the decision until an authorized reviewer acts.'):b?t('يملك المسؤول صلاحية مراجعة الطلب وتسجيل قراره. يستطيع مقدّم الطلب متابعة النتيجة.','The manager can review the request and record a decision. The requester can follow the outcome.'):t('يستطيع النائب مراجعة الطلب خلال فترة التفويض. يظهر في السجل من اتخذ القرار.','The delegate can review during the active period. The history identifies who made the decision.'),a&&!b ? .33:.67]],
    docs:[
      pick(t('النسخة المرتبطة بالردّ','Revision in reply'),t('جدول الكميات ١|جدول الكميات ٢','Schedule v1|Schedule v2')),
      pick(t('المرجع','Reference'),t('خطاب المناقصة|خطاب مستقل','Tender letter|Separate letter')),
      (a,b)=>[t('مسودة الصادر','Outgoing draft'),(b?'OUT-042':'TND-27')+' · V'+(a+1),b?t('المسودة مستقلة. اربطها بالوارد لتتبّع الاستفسار والرد في السجل نفسه.','This draft stands alone. Link it to the incoming letter to trace the full exchange.'):a?t('يربط الردّ الاستفسار بجدول الكميات المعدّل. يبقى الإصدار الأول محفوظًا للرجوع إليه.','The reply references the revised quantities. The original remains available.'):t('يرتبط الردّ بالاستفسار، لكنه يشير إلى جدول سابق. راجع النسخة قبل الإرسال.','The reply is linked but cites an earlier schedule. Check the revision before sending.'),b ? .25:a?1:.55]],
    studio:[
      pick(t('نشاط المورّد','Supplier activity'),t('خدمات النقل|توريد القرطاسية','Transport|Office supplies')),
      pick(t('نسخة النموذج','Form version'),t('المسودة الجديدة|المنشور سابقًا','New draft|Previous version')),
      (a,b)=>[t('معاينة التسجيل','Registration preview'),t('الإصدار ','Version ')+(b?'1':'2'),b?t('حقلان فقط. يبقى الطلب القديم مطابقًا للنموذج الذي أُرسل به.','Two fields. Earlier submissions keep the original form.'):a?t('اسم الشركة ورقم السجل. لا يحتاج مورّد القرطاسية إلى إدخال تصريح نقل.','Company name and registration. Office suppliers are not asked for a transport permit.'):t('اسم الشركة ورقم السجل ورقم تصريح النقل. ظهر السؤال الثالث لأن النشاط يتطلبه.','Company name, registration and transport permit. The activity triggers the third field.'),!a&&!b?1:.667]],
    insight:[
      pick(t('المنطقة','Region'),t('كل الفروع|مسقط|ظفار','All branches|Muscat|Dhofar')),
      pick(t('أساس المقارنة','Compare'),t('المبيعات المرحّلة|كشف الفرع شامل المسودات','Posted sales|Branch sheet including drafts')),
      (a,b)=>{
        const fixed=[60000,38400,21600][a],extra=a===2?0:6400,total=fixed+(b?extra:0);
        return [b?t('قيمة الكشف','Spreadsheet total'):t('إجمالي التقرير','Report total'),omr(total),!extra?t('لا توجد صفقة معلّقة في ظفار. يتطابق الكشف والتقرير.','No pending sale in Dhofar. Both totals match.'):b?t('يضمّ الكشف مسودة بقيمة ٦٬٤٠٠ ريال. لا تدخل في التقرير حتى الترحيل.','The sheet includes an OMR 6,400 draft. It remains outside the report until posted.'):t('استُبعدت صفقة مسقط المعلّقة بقيمة ٦٬٤٠٠ ريال من إجمالي التقرير.','The OMR 6,400 pending Muscat sale is excluded from the posted report.'),total/66400]
      }],
    geo:[
      pick(t('نطاق البحث','Search radius'),t('٢٫٥ كم|١ كم|٥ كم','2.5 km|1 km|5 km')),
      pick(t('المحطة الأقرب','Nearest station'),t('بانتظار التفتيش|سُجّلت الزيارة','Awaiting inspection|Visit logged')),
      (a,b)=>{
        const left=(a===2?2:1)-b;
        return [t('زيارات متبقية ضمن النطاق','Visits remaining in range'),num(left),left===0?t('اكتمل التفتيش ضمن النطاق. وسّع البحث لمعاينة المواقع الأخرى.','All sites in range are covered. Widen the search to see more.'):b?t('تبقى المحطة على بُعد ٤٫٦ كم. الزيارتان الأقرب مسجّلتان.','The site at 4.6 km remains. Both nearer stations have inspections.'):t('ابدأ بالمحطة على بُعد ٨٠٠ متر. تُحسب المسافة بخط مستقيم.','Start with the site 800 m away. Distance is measured in a straight line.'),1-left/3]
      }],
    assets:[
      pick(t('آخر عهدة مسجّلة','Recorded handover'),t('فرع السيب|فرع الخوير','Seeb branch|Al Khuwair branch')),
      pick(t('موقع مسح الملصق','Scan location'),t('فرع الخوير|فرع السيب','Al Khuwair branch|Seeb branch')),
      (a,b)=>[t('نتيجة الجرد','Stocktake result')+' · '+(b?t('السيب','Seeb'):t('الخوير','Al Khuwair')),a!==b?t('الموقع مطابق','Location matched'):t('اختلاف الموقع','Location mismatch'),a!==b?t('يطابق موقع الجهاز سجل العهدة. راجع حركة التسليم عند الحاجة.','The device is where its record indicates. Review the handover history if needed.'):t('راجع عملية النقل الأخيرة قبل تعديل العهدة. يظل المستلم المسجّل كما هو بعد المسح.','Check the last handover before changing custody. The scan leaves the recorded holder unchanged.'),a!==b?1:.5]],
    shield:[
      pick(t('مرجع الدليل','Evidence reference'),t('كشف الربع الأول|كشف الربع الثاني','Q1 access list|Q2 access list')),
      pick(t('قرار المراجع','Review decision'),t('إعادة للتصحيح|اعتماد الدليل','Return for correction|Approve evidence')),
      (a,b)=>[t('متابعة الضابط','Control review'),!b?t('إجراء مفتوح','Action open'):a?t('تمت المراجعة','Reviewed'):t('فترة مختلفة','Period mismatch'),!b?t('سجّل السبب والموعد ليعرف المالك ما يجب تصحيحه. يظل إجراء المتابعة مفتوحًا.','Record a reason and due date. The owner can see what to correct and the action stays open.'):a?t('شمل القرار كشف الربع المطلوب. يظل قبول الخطر قرارًا مستقلًا.','The review covers the right quarter. Accepting the underlying risk is a separate decision.'):t('المرجع يخص الربع السابق. أعده إلى المالك للحصول على كشف الفترة المطلوبة.','The reference covers the previous quarter. Return it to the owner for the current list.'),a&&b?1:.5]]
  }[app];
  const inputs=config.slice(0,2).map(([caption,items])=>{
    const label=document.createElement('label'),select=document.createElement('select');
    label.append(caption,select);items.forEach((v,i)=>select.add(new Option(v,i)));
    controls.append(label);select.addEventListener('change',render);return select
  });
  function render(){
    const [label,value,description,share]=config[2](...inputs.map(i=>i.selectedIndex));
    const small=document.createElement('span'),big=document.createElement('bdi'),note=document.createElement('span'),bar=document.createElement('i');
    small.textContent=label;big.textContent=value;note.textContent=description;bar.setAttribute('aria-hidden','true');bar.style.setProperty('--fill',Math.round(100*share)+'%');
    result.replaceChildren(small,big,bar,note);
  }
  render();
  area.querySelector('button').onclick=()=>{inputs.forEach(i=>i.selectedIndex=0);render();inputs[0].focus()};
  const scope=[consoleBox,...document.querySelectorAll('#modules a.card,.strip')];
  if('IntersectionObserver' in window){
    const io=new IntersectionObserver(entries=>{for(const entry of entries)entry.target.classList.toggle('ls-visible',entry.isIntersecting)},{threshold:.1});
    scope.forEach(el=>io.observe(el));
  }else scope.forEach(el=>el.classList.add('ls-visible'));
  // The hero shortcut should land on an operable field, even when the story wraps on a phone.
  for (const link of document.querySelectorAll('a[href="#case"]')) {
    link.addEventListener('click', event => {
      if (event.defaultPrevented || event.metaKey || event.ctrlKey || event.altKey || event.shiftKey) return;
      requestAnimationFrame(() => {
        if (location.hash !== '#case') return;
        inputs[0].focus({preventScroll:true});
        if (window.innerWidth < 980 || window.innerHeight < 690) {
          inputs[0].scrollIntoView({block:'center',behavior:'instant'});
        }
      });
    });
  }
  area.hidden=false;
  const mini=q('.ls-mini');
  mini.hidden=false;
  const jump=()=>{if(location.hash==='#example'){mini.open=true;q('#example').scrollIntoView({block:'center'})}};
  window.addEventListener('hashchange',jump);
  jump();
  q('.ls-controls').hidden=false;
})();
