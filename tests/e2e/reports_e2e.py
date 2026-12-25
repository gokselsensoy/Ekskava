"""Kamyon birimleri, puantaja bağlı ödeme, müşteri tahsilatı/peşinat, raporlar ve Excel uçtan uca senaryoları.
Kullanım: python reports_e2e.py [http://localhost:5219]   (her çalışmada yeni bir test şirketi açar)"""
import io, json, re, sys, time, urllib.error, urllib.request, zipfile
B=(sys.argv[1] if len(sys.argv)>1 else 'http://localhost:5219')+'/api'
def raw(m, path, body=None, tok=None):
    r=urllib.request.Request(B+path, method=m, data=json.dumps(body).encode() if body is not None else None, headers={'Content-Type':'application/json', **({'Authorization':'Bearer '+tok} if tok else {})})
    try:
        with urllib.request.urlopen(r) as x: return x.status, x.read(), x.headers
    except urllib.error.HTTPError as e: return e.code, e.read(), e.headers
def req(*a, **k):
    s,t,_=raw(*a,**k); return s,(json.loads(t) if t else None)
fails=0
def ok(c,msg):
    global fails; fails+=not c; print(('PASS ' if c else 'FAIL ')+msg)
stamp=str(int(time.time()*1000))
s,j=req('POST','/auth/register',{'companyName':'Rapor Test','fullName':'Rapor Patron','email':f'rapor{stamp}@test.local','password':'Test1234!'}); assert s==200,(s,j)
T=j['token']
def get(p):
    s,r=req('GET',p,tok=T); assert s==200,(p,s,r); return r
def post(p,b):
    s,r=req('POST',p,b,T); assert s==200,(p,s,r); return r
def bad(m,p,b,msg):
    s,r=req(m,p,b,T); ok(s==400,f"{msg}: {(r or {}).get('detail') or (r or {}).get('errors')}")
def log(i): return get('/worklogs/'+i)
P='from=2026-12-01&to=2026-12-20'

# --- makine birimleri ---
PRICE={'Hour':'defaultHourlyBillingRate','Trip':'pricePerTrip','CubicMeter':'pricePerM3','Kilogram':'pricePerKg'}
def machine(name,type_,unit,price,meter='Odometer',**more): return {'name':name,'type':type_,'ownership':'Owned','meterType':meter,'currentMeterReading':0,PRICE[unit]:price,**more}
bad('POST','/machines',machine('K','DumpTruck','Hour',100),'kamyon saatlik olamaz')
bad('POST','/machines',machine('K','Excavator','Trip',100),'kepçe seferlik olamaz')
kepce=post('/machines',machine('Kepçe','Excavator','Hour',2000,'HourMeter'))
kSefer=post('/machines',machine('Kamyon Sefer','DumpTruck','Trip',1500)); kM3=post('/machines',machine('Kamyon M3','DumpTruck','CubicMeter',120.5)); kKg=post('/machines',machine('Kamyon Kg','DumpTruck','Kilogram',0.125))
# --- hızlı ekleme: müşteri + şantiye tek adımda ---
site1=post('/sites',{'name':'Merkez Şantiye','newCustomerName':'Yıldız İnşaat','status':'Active'})
lk=get('/company/lookups'); s1=next(x for x in lk['sites'] if x['id']==site1); cust=s1['customerId']
ok(s1['customerName']=='Yıldız İnşaat' and any(c['id']==cust for c in lk['customers']),'müşteri ve şantiye birlikte eklendi')
site2=post('/sites',{'name':'Sahil Şantiye','customerId':cust,'status':'Active','pricePerTrip':1800})
def drv(name,ptype,amt): return post('/drivers',{'fullName':name,'employmentType':'Subcontractor','initialRate':{'effectiveFrom':'2026-11-01','payType':ptype,'amount':amt,'overtimeEnabled':False}})
saatlik=drv('Ali Saatlik','Hourly',500); yevmiye=drv('Veli Yevmiye','Daily',3000)
flags={d['id']:d['paidHourly'] for d in get('/company/lookups')['drivers']}; ok(flags[saatlik] and not flags[yevmiye],'saatlik operatör işaretli')
# --- puantaj ---
def wl(d,m,day,**k): return {'driverId':d,'machineId':m,'workDate':f'2026-12-{day:02}','siteId':site1,**k}
bad('POST','/worklogs',wl(yevmiye,kSefer,1),'sefersiz kamyon puantajı')
bad('POST','/worklogs',wl(yevmiye,kM3,1,tripCount=3),'m³ girilmemiş')
bad('POST','/worklogs',wl(saatlik,kSefer,1,tripCount=3),'saatlik operatörde saat zorunlu')
bad('POST','/worklogs',wl(yevmiye,kepce,1),'kepçede saat zorunlu')
w1=post('/worklogs',wl(saatlik,kepce,1,workedHours=8)); x=log(w1); ok(x['billingAmount']==16000 and x['driverCost']==4000 and x['billingUnit']=='Hour','kepçe 8 sa × 2.000 = 16.000')
ok(x['customerName']=='Yıldız İnşaat','puantajda müşteri adı')
w2=post('/worklogs',wl(yevmiye,kSefer,2,tripCount=10)); x=log(w2); ok(x['billingAmount']==15000 and x['driverCost']==3000 and x['workedHours']==0,'kamyon 10 sefer × 1.500 = 15.000, saatsiz yevmiye 3.000')
w3=post('/worklogs',{**wl(yevmiye,kSefer,3,tripCount=10),'siteId':site2}); ok(log(w3)['billingAmount']==18000,'şantiyenin sefer fiyatı (1.800) geçerli')
w4=post('/worklogs',wl(yevmiye,kM3,4,volumeM3=40)); ok(log(w4)['billingAmount']==4820,'40 m³ × 120,50 = 4.820')
w5=post('/worklogs',wl(yevmiye,kKg,5,weightKg=25400)); ok(log(w5)['billingAmount']==3175,'25.400 kg × 0,125 = 3.175')
s,_=req('PUT',f'/worklogs/{w5}/correct',{**wl(yevmiye,kKg,5,weightKg=20000),'billingUnit':'Kilogram','billingHourlyRate':0.2,'dieselPrice':55.5,'reason':'Kantar fişi'},T); x=log(w5); ok(s==204 and x['billingAmount']==4000 and x['dieselPrice']==55.5,'düzeltme: 20.000 kg × 0,20, mazot elle')
s,_=req('PUT',f'/worklogs/{w5}/correct',{**wl(yevmiye,kepce,5,workedHours=2),'reason':'Makine yanlış'},T); x=log(w5); ok(x['billingUnit']=='Hour' and x['billingAmount']==4000,'makine değişince birim ve fiyat onunkine döner')
s,_=req('PUT',f'/worklogs/{w5}/correct',{**wl(yevmiye,kKg,5,weightKg=20000),'billingHourlyRate':0.2,'reason':'Geri'},T); ok(log(w5)['billingAmount']==4000,'geri kamyona alındı')
# --- puantaja bağlı ödeme ---
def pay(d,amt,al,type_='Salary',day=10,**k): return {'driverId':d,'date':f'2026-12-{day}','type':type_,'amount':amt,'method':'Cash','allocations':[{'workLogId':i,'amount':a} for i,a in al],**k}
op=get(f'/driverpayments/open-worklogs?driverId={yevmiye}'); ok(len(op)==4 and sum(o['remaining'] for o in op)==12000,'ödenmemiş 4 puantaj, 12.000')
bad('POST','/driverpayments',pay(yevmiye,5000,[(w2,3500)]),'puantajın ücretinden fazlası')
bad('POST','/driverpayments',pay(yevmiye,1000,[(w2,1500)]),'ödemeden fazla dağıtım')
bad('POST','/driverpayments',pay(saatlik,1000,[(w2,1000)]),'başka operatörün puantajı')
p1=post('/driverpayments',pay(yevmiye,1000,[(w2,1000)])); x=log(w2); ok(x['paidAmount']==1000 and x['remainingAmount']==2000 and not x['isPaid'],'kısmi ödeme: 1.000 / 3.000')
p2=post('/driverpayments',pay(yevmiye,5500,[(w2,2000),(w3,3000)])); ok(log(w2)['isPaid'] and log(w3)['isPaid'],'bir ödeme iki puantajı kapattı')
pl=get(f'/driverpayments?driverId={yevmiye}')['page']['items']; r=next(i for i in pl if i['id']==p2); ok(len(r['allocations'])==2 and r['unallocatedAmount']==500,'ödemede puantajlar görünür, 500 açıkta')
ok(len(get(f'/worklogs/{w2}/payments'))==2,'puantajda iki ödeme görünür')
q=get(f'/worklogs?driverId={yevmiye}&paid=true')['page']['totalCount']; u=get(f'/worklogs?driverId={yevmiye}'); ok(q==2 and u['summary']['unpaidCost']==6000,'ödendi filtresi 2, ödenmemiş 6.000')
due=get(f'/settlements/due/{yevmiye}?{P}'); ok(due['netAmount']==5500 and due['directPaidAmount']==6000,'hesap kapatma: 6.000 - 500 açık ödeme = 5.500 → '+str(due['netAmount']))
s,r=req('DELETE','/records/WorkLog/'+w2,tok=T); ok(s==400,'ödemesi olan puantaj silinemez')
upd={**pay(yevmiye,5500,[]),'type':'Salary','description':'not'}; upd.pop('allocations')
s,_=req('PUT','/driverpayments/'+p2,upd,T); ok(s==204 and log(w3)['isPaid'],'bağlantı gönderilmezse korunur')
s,_=req('PUT','/driverpayments/'+p2,pay(yevmiye,2000,[(w2,1000),(w4,1000)]),T); ok(s==204 and log(w2)['paidAmount']==2000 and log(w3)['paidAmount']==0 and log(w4)['paidAmount']==1000,'ödeme başka puantajlara kaydırıldı')
s,_=req('DELETE','/driverpayments/'+p1,tok=T); ok(s==204 and log(w2)['paidAmount']==1000,'ödeme silinince puantaj geri açılır')
due=get(f'/settlements/due/{yevmiye}?{P}'); ok(due['netAmount']==10000,'kalan 10.000 → '+str(due['netAmount']))
s,sid=req('POST','/settlements',{'driverId':yevmiye,'from':'2026-12-01','to':'2026-12-20','expectedNetAmount':10000,'paidDate':'2026-12-18','method':'Cash'},T); ok(s==200,'kalan hesap kapatmayla ödendi')
x=log(w2); pp=get(f'/worklogs/{w2}/payments'); ok(x['isPaid'] and x['paidAmount']==3000 and sorted(i['amount'] for i in pp)==[1000,2000],'kısmi + kapatma = tam ödeme')
bal=get(f'/reports/driver-statement?driverId={yevmiye}&{P}')['balance']; ok(bal['closingBalance']==0,'ekstre 0 → '+str(bal['closingBalance']))
bad('DELETE','/driverpayments/'+p2,None,'kapatılmış puantajın ödemesi silinemez')
# --- müşteri ödemeleri, peşinat ---
def cp(amt,type_='Payment',day=5,site=None): return {'customerId':cust,'siteId':site,'date':f'2026-12-{day:02}','type':type_,'amount':amt,'method':'BankTransfer'}
other=post('/customers',{'name':'Başka Müşteri'}); bad('POST','/customerpayments',{**cp(1),'customerId':other,'siteId':site1},'şantiye başka müşterinin')
c0=post('/customerpayments',{**cp(5000,'Advance'),'date':'2026-11-25'}); c1=post('/customerpayments',cp(20000,'Advance',3)); c2=post('/customerpayments',cp(10000,'Payment',15,site1))
y=get(f'/customerpayments?customerId={cust}'); ok(y['summary']['totalAmount']==35000 and y['summary']['advanceAmount']==25000,'toplam 35.000, peşinat 25.000')
total=16000+15000+18000+4820+4000
st=get(f'/reports/site-statement?customerId={cust}&{P}'); ok(st['totalBilling']==total and st['openingBalance']==-5000 and st['advanceReceived']==20000 and st['paymentReceived']==10000 and st['closingBalance']==total-35000,f"müşteri dökümü kalan {st['closingBalance']}")
ok(len(st['siteTotals'])==2 and st['hourlyBilling']==16000,'iki şantiye toplamı ayrı')
s1t=get(f'/reports/site-statement?siteId={site1}&{P}'); ok(s1t['closingBalance']==total-18000-10000 and s1t['unassignedPayments']==25000,'tek şantiye: genel peşinat hesaba katılmaz, not olarak verilir')
s,_=req('DELETE','/customers/'+cust,tok=T); ok(s==400,'ödemesi olan müşteri silinemez'); s,_=req('DELETE','/sites/'+site1,tok=T); ok(s==400,'ödemesi olan şantiye silinemez')
bad('PUT','/sites/'+site1,{'name':'Merkez Şantiye','customerId':other,'status':'Active'},'ödemesi olan şantiyenin müşterisi değişmez')
# --- genel özet ---
post('/fuelentries',{'machineId':kepce,'date':'2026-12-05','fuelType':'Diesel','liters':100,'totalAmount':5000,'paymentMethod':'CompanyCard'})
post('/fuelentries',{'driverId':saatlik,'machineId':kepce,'date':'2026-12-06','fuelType':'Diesel','liters':10,'totalAmount':600,'paymentMethod':'PaidByDriver'})
post('/expenses',{'date':'2026-12-06','category':'Parts','amount':1200,'paymentMethod':'Cash'})
ok(get('/fuelentries?paymentMethod=PaidByDriver')['summary']['totalAmount']==600,'yakıt: cepten ödeme filtresi')
o=get(f'/reports/overview?{P}')
ok(o['billing']==total and o['tripBilling']==33000 and o['weightBilling']==4000,'ciro '+str(o['billing']))
ok(o['driverCost']==16000 and o['fuelAmount']==5600 and o['expenseAmount']==1200 and o['totalCost']==22800 and o['netProfit']==total-22800,'gider 22.800, kâr '+str(o['netProfit']))
ok(o['customerReceived']==30000 and o['driverPaid']==12000 and o['cashOut']==18200 and o['netCash']==11800,'kasa 30.000 - 18.200 = 11.800 → '+str(o['netCash']))
ok(o['driverOwed']==4600 and o['customerReceivable']==total-35000,'operatöre borç 4.000 + 600 cepten → '+str(o['driverOwed']))
mr={m['machineId']:m for m in get(f'/reports/machines?{P}')['machines']}; ok(mr[kKg]['billingAmount']==4000 and mr[kKg]['weightKg']==20000,'kg kamyonu makine raporunda')
sr={x['siteId']:x for x in get(f'/reports/sites?{P}')['sites']}; ok(sr[site2]['totalBilling']==18000 and sr[site2]['tripBilling']==18000,'sefer tutarı iki kez sayılmaz')
ms=get(f'/reports/machine-statement?machineId={kepce}&{P}'); ok(len(ms['lines'])==1 and len(ms['fuel'])==2,'makine dökümü')
# --- Excel ---
def excel(q):
    s,b,h=raw('GET',f'/reports/excel?{P}&{q}',tok=T); assert s==200,(q,s,b[:300])
    z=zipfile.ZipFile(io.BytesIO(b)); names=re.findall(r'<(?:x:)?sheet [^>]*?name="([^"]+)"',z.read('xl/workbook.xml').decode()); xml=''.join(z.read(n).decode() for n in z.namelist() if n.startswith('xl/worksheets/sheet') or n=='xl/sharedStrings.xml')
    return names,xml,h.get('Content-Disposition','')
def has(xml,v): return re.search(r'<(?:x:)?v>'+re.escape(str(v))+r'(?:\.0+)?</',xml) is not None
n,x,h=excel('kind=Overview'); ok(len(n)==9 and has(x,total) and 'SUM(' in x,'genel özet: '+', '.join(n))
n,x,h=excel('kind=Payroll'); ok(n[0]=='Özet' and n[-2:]==['Puantajlar','Ödemeler'] and {'Ali Saatlik','Veli Yevmiye'}<=set(n) and x.count('hesap dökümü')==len(n)-3 and 'Ali Saatlik' in x and 'Veli Yevmiye' in x,'toplu operatör dosyası')
n,x,h=excel(f'kind=Driver&driverId={yevmiye}'); ok('BU TARİHLER İÇİNDE TOPLAM ÖDENEN' in x and has(x,12000) and 'Ali Saatlik' not in x and 'Veli-Yevmiye' in h,'tek operatör: '+h)
n,x,h=excel(f'kind=Statement&customerId={cust}'); ok('Peşinat' in x and 'Sahil Şantiye' in x and has(x,total-35000) and 'Operatör ücreti' not in x and has(x,'55.5'),'müşteri hakedişi: peşinat, mazot fiyatı var; operatör ücreti yok')
n,x,h=excel(f'kind=Statement&siteId={site2}&hideDriverNames=true'); ok('Veli Yevmiye' not in x and 'Merkez Şantiye' not in x,'şantiye hakedişi, operatör adı gizli')
for q in ('kind=Machines',f'kind=Machine&machineId={kSefer}','kind=Sites','kind=Customers'): n,x,h=excel(q); ok(len(n)>=2,q.split('&')[0]+': '+', '.join(n))
s,_,_=raw('GET',f'/reports/excel?{P}&kind=Driver',tok=T); ok(s==400,'operatör seçilmeden dosya verilmez')
s,b,_=raw('GET','/reports/excel?from=2020-01-01&to=2020-01-31&kind=Overview',tok=T); ok(s==200,'kayıtsız dönem de açılır')
# --- çok fiyatlı kamyon: puantajda birim seçimi ---
coklu=post('/machines',machine('Çok Fiyatlı','DumpTruck','Trip',1000,pricePerKg=0.5)); mm=next(m for m in get('/company/lookups')['machines'] if m['id']==coklu)
ok(mm['unitPrices']=={'Trip':1000,'Kilogram':0.5} and mm['units']==['Trip','CubicMeter','Kilogram'],'yönetici üç birimi ve girilen fiyatları görür')
oz=drv('Özel Operatör','Hourly',500); PO='from=2026-12-01&to=2026-12-20'
a=post('/worklogs',wl(oz,coklu,8,workedHours=8,tripCount=4,weightKg=3000)); x=log(a); ok(x['billingUnit']=='Trip' and x['billingAmount']==4000,'birim seçilmezse ilk fiyatlı birim: 4 sefer × 1.000')
b=post('/worklogs',wl(oz,coklu,9,workedHours=8,weightKg=3000,billingUnit='Kilogram')); x=log(b); ok(x['billingUnit']=='Kilogram' and x['billingAmount']==1500,'kg seçilince 3.000 × 0,5')
bad('POST','/worklogs',wl(oz,coklu,9,workedHours=8,billingUnit='Hour'),'kamyonda saat birimi seçilemez'); bad('POST','/worklogs',wl(oz,kepce,9,workedHours=8,tripCount=2,billingUnit='Trip'),'kepçede sefer birimi seçilemez')
bad('POST','/worklogs',wl(oz,coklu,9,workedHours=8,tripCount=3,billingUnit='Kilogram'),'kg seçilip kg girilmemiş')
s,_=req('PUT',f'/worklogs/{b}/correct',{**wl(oz,coklu,9,workedHours=8,weightKg=3000,tripCount=2),'billingUnit':'Trip','reason':'Seferle anlaşıldı'},T); x=log(b); ok(s==204 and x['billingUnit']=='Trip' and x['billingHourlyRate']==1000 and x['billingAmount']==2000,'düzeltmede birim değişince o birimin fiyatı gelir')
# --- özel tutar ---
pp=get(f'/worklogs/pay-preview?driverId={oz}&workDate=2026-12-10&hours=8'); ok(pp['cost']==4000 and pp['payRate']==500,'formda operatörün normal ücreti')
c=post('/worklogs',{**wl(oz,kepce,10,workedHours=8),'useCustomAmounts':True,'customBillingAmount':32000,'customDriverCost':2000}); x=log(c)
ok((x['billingAmount'],x['normalBillingAmount'],x['billingHourlyRate'])==(32000,16000,2000) and (x['driverCost'],x['normalDriverCost'],x['payRate'])==(2000,4000,500),'özel tutar geçerli, birim fiyat ve tarife aynı')
d=post('/worklogs',{**wl(oz,kepce,11,workedHours=8),'useCustomAmounts':True,'customDriverCost':8000}); x=log(d); ok(x['driverCost']==8000 and x['billingAmount']==16000 and x['normalBillingAmount'] is None,'yalnızca operatöre özel tutar')
bad('POST','/worklogs',{**wl(oz,kepce,12,workedHours=8),'useCustomAmounts':True},'tik var tutar yok'); bad('POST','/worklogs',{**wl(oz,kepce,12,workedHours=8),'useCustomAmounts':True,'customBillingAmount':-1},'eksi tutar')
s,_=req('PUT',f'/worklogs/{c}/correct',{**wl(oz,kepce,10,workedHours=10),'reason':'Saat'},T); x=log(c); ok((x['billingAmount'],x['normalBillingAmount'],x['driverCost'],x['normalDriverCost'])==(32000,20000,2000,5000),'saat düzelince özel tutar korunur, normali yenilenir')
rv=get(f'/records/WorkLog/{d}/revisions') ; s,_=req('PUT',f'/worklogs/{d}/correct',{**wl(oz,kepce,11,workedHours=8),'useCustomAmounts':False,'reason':'Vazgeçildi'},T); x=log(d); ok(x['driverCost']==4000 and x['normalDriverCost'] is None and len(get(f'/records/WorkLog/{d}/revisions'))==len(rv)+1,'özel tutar kaldırılınca tarifeye döner, geçmişe yazılır')
post('/driverpayments',pay(oz,1500,[(c,1500)],day=12)); s,_=req('PUT',f'/worklogs/{c}/correct',{**wl(oz,kepce,10,workedHours=10),'useCustomAmounts':True,'customBillingAmount':32000,'customDriverCost':1000,'reason':'x'},T); ok(s==400,'özel tutar ödenenin altına inemez')
bad('POST','/driverpayments',pay(oz,1000,[(c,1000)]),'özel tutardan fazlası ödenemez')
due=get(f'/settlements/due/{oz}?{PO}'); l=next(i for i in due['items']['workLogs'] if i['id']==c); ok(l['amount']==500 and l['normalCost']==5000,'hesap kapatmada kalan özel tutara göre')
op=get(f'/driverpayments/open-worklogs?driverId={oz}'); ok(next(i for i in op if i['id']==c)['normalCost']==5000,'ödeme listesinde işaretli')
ds=get(f'/reports/driver-statement?driverId={oz}&{PO}'); ok(ds['balance']['workEarnings']==4000+4000+2000+4000 and [i['normalCost'] for i in ds['lines']].count(5000)==1,'operatör ekstresi özel tutarla: '+str(ds['balance']['workEarnings']))
st=get(f'/reports/site-statement?customerId={cust}&{PO}'); ok([i['billingAmount'] for i in st['lines'] if i['isCustomAmount']]==[32000] and 'normal' not in json.dumps(st).lower() and 'cost' not in json.dumps(st).lower(),'müşteri dökümünde özel tutar var; normal tutar ve operatör ücreti yok')
n,x,h=excel(f'kind=Driver&driverId={oz}'); ok('Özel tutar (normali 5.000 ₺)' in x and '20.000' not in x and has(x,500),'operatör dosyasında bildirim var, saatlik ücret aynı')
n,x,h=excel(f'kind=Statement&customerId={cust}'); ok('>Özel tutar<' in x and 'normali' not in x and has(x,32000) and not has(x,20000.0) and 'Kazanç' not in x and 'Ücret' not in x,'müşteri dosyasında normal tutar ve operatör parası yok')
n,x,h=excel(f'kind=Machine&machineId={kepce}'); ok('Özel tutar (normali 20.000 ₺)' in x and 'Özel tutar (normali 5.000 ₺)' in x,'makine dosyasında iki taraf')
post('/drivers',{'fullName':'Ali Saatlik','employmentType':'Employee'}); u=drv("Çok/Uzun: İsimli [Operatör] O'Neil Karabasmazoğlu",'Daily',100); u2=drv('ali saatlik','Daily',100)
for i in (u,u2): post('/worklogs',wl(i,kepce,13,workedHours=1))
n,x,h=excel('kind=Payroll'); ok(all(len(i)<=31 for i in n) and len({i.lower() for i in n})==len(n) and 'Özel Operatör' in n and 'Özel tutar (normali 5.000 ₺)' in x,'aynı/uzun isimli operatörlere ayrı sayfa: '+', '.join(n))
# --- operatör gözünden ---
op=post('/drivers',{'fullName':'Can Operatör','employmentType':'Employee','account':{'email':f'can{stamp}@test.local','username':'can'+stamp[-7:],'password':'Test1234!'}})
ow=post('/worklogs',{**wl(op,kepce,7,workedHours=8),'useCustomAmounts':True,'customBillingAmount':777})
req('PUT',f'/worklogs/{ow}/correct',{**wl(op,kepce,7,workedHours=9),'billingHourlyRate':2500,'reason':'Saat'},T)
s,j=req('POST','/auth/login',{'login':'can'+stamp[-7:],'password':'Test1234!'}); D=j['token']
s,r=req('GET','/worklogs',tok=D); i=r['page']['items'][0]; ok(i['customerName'] is None and i['billingHourlyRate'] is None and i['billingAmount'] is None and i['normalBillingAmount'] is None,'operatör müşteri fiyatını görmez')
s,r=req('GET','/company/lookups',tok=D); ok(all(m['unitPrices'] is None for m in r['machines']) and all(x['customerId'] is None and x['pricePerTrip'] is None for x in r['sites']) and not r['allSites'] and any(m['billingUnit']=='Trip' for m in r['machines']),'operatör listesinde fiyat/müşteri yok, birim var')
codes=[raw(m,p,b,D)[0] for m,p,b in (('GET',f'/reports/overview?{P}',None),('GET',f'/reports/excel?{P}&kind=Payroll',None),('GET','/customerpayments',None),('POST','/customerpayments',cp(1)),('GET',f'/driverpayments/open-worklogs?driverId={saatlik}',None),('GET',f'/worklogs/{w1}/payments',None),('GET',f'/reports/customers?{P}',None),('POST','/sites',{'name':'x','status':'Active'}))]
ok(all(c==403 for c in codes),'operatöre kapalı uçlar 403: '+str(codes))
s,r=req('GET',f'/records/WorkLog/{ow}/revisions',tok=D); f=[c['field'] for v in r for c in v['changes']]; ok('Çalışma saati' in f and not any(c.startswith('Fatura') for c in f),'operatör geçmişte müşteri tutarını görmez: '+str(f))
um=next(m for m in req('GET','/company/lookups',tok=D)[1]['machines'] if m['id']==coklu); ok(um['units']==['Trip','Kilogram'],'operatöre yalnızca fiyatı girilmiş birimler sunulur')
s,oi=req('POST','/worklogs',{'machineId':coklu,'workDate':'2026-12-14','weightKg':1000,'billingUnit':'Kilogram','useCustomAmounts':True,'customDriverCost':99999,'customBillingAmount':1},D); x=log(oi); ok(s==200 and x['billingAmount']==500 and x['normalDriverCost'] is None and x['normalBillingAmount'] is None,'operatör birim seçer ama özel tutar giremez')
s,_=req('PUT','/worklogs/'+oi,{'machineId':coklu,'workDate':'2026-12-14','weightKg':1000,'tripCount':3,'billingUnit':'Trip'},D); ok(s==204 and log(oi)['billingAmount']==3000,'operatör birimi değiştirince fiyat da değişir')
req('PUT',f'/worklogs/{oi}/correct',{**wl(op,coklu,14,tripCount=3),'siteId':None,'useCustomAmounts':True,'customBillingAmount':9000,'reason':'x'},T); s,_=req('PUT','/worklogs/'+oi,{'machineId':coklu,'workDate':'2026-12-14','tripCount':5},D); x=log(oi); ok(s==204 and x['billingAmount']==9000 and x['normalBillingAmount']==5000,'operatör düzenlese de patronun özel tutarı korunur')
ok(raw('GET',f'/worklogs/pay-preview?driverId={oz}&workDate=2026-12-10&hours=8',None,D)[0]==403,'ücret önizlemesi operatöre kapalı')
# Operatörün açabildiği her uçta, müşteri tarafına özgü rakamlar (fiyat ve tutarlar) hiç geçmemeli.
gizli=post('/machines',machine('Gizli Kepçe','Excavator','Hour',7391.5,'HourMeter')); gs=post('/sites',{'name':'Gizli Şantiye','customerId':cust,'status':'Active','pricePerTrip':6427.25})
g1=post('/worklogs',{**wl(op,gizli,15,workedHours=3),'siteId':gs}); g2=post('/worklogs',{**wl(op,gizli,16,workedHours=2),'siteId':gs,'useCustomAmounts':True,'customBillingAmount':58613})
req('PUT',f'/worklogs/{g2}/correct',{**wl(op,gizli,16,workedHours=2),'siteId':gs,'useCustomAmounts':True,'customBillingAmount':58614,'reason':'x'},T)
leak=[]
for p in ('/worklogs','/worklogs/'+g1,'/worklogs/'+g2,f'/records/WorkLog/{g1}/revisions',f'/records/WorkLog/{g2}/revisions','/company/lookups','/dashboard/driver',f'/reports/driver-statement?{PO}','/driverpayments','/fuelentries','/expenses','/auth/me','/machines','/sites','/customers','/alerts','/company/settings',f'/worklogs/{g1}/payments'):
    c,b,_=raw('GET',p,None,D); t=json.dumps(json.loads(b),ensure_ascii=False) if b else ''; leak+=[(p,v) for v in ('7391','6427','58613','58614','22174','14783','Yıldız') if v in t]
ok(not leak,'operatör hiçbir uçta müşteri adı, fiyatı, tutarı görmez: '+str(leak))
# --- başka şirket ---
s,j=req('POST','/auth/register',{'companyName':'Rakip','fullName':'Rakip Patron','email':f'rakip{stamp}@test.local','password':'Test1234!'}); T2=j['token']
codes=[raw(m,p,b,T2)[0] for m,p,b in (('GET',f'/reports/site-statement?customerId={cust}&{P}',None),('GET',f'/reports/excel?{P}&kind=Statement&customerId={cust}',None),('GET',f'/reports/machine-statement?machineId={kepce}&{P}',None),('DELETE','/customerpayments/'+c1,None),('POST','/customerpayments',cp(1)))]
s,o2=req('GET',f'/reports/overview?{P}',tok=T2); s,lp=req('GET',f'/worklogs/{w2}/payments',tok=T2)
ok(all(c==404 for c in codes) and o2['billing']==0 and lp==[],'başka şirketin verisi görünmez: '+str(codes))
print('\n%s'%('TÜMÜ GEÇTİ' if not fails else f'{fails} HATA')); sys.exit(bool(fails))
