"""Hesap kapatma uçtan uca senaryoları. BOŞ bir test veritabanına bağlı API'ye karşı çalıştırın.
Kullanım: python settlements_e2e.py [http://localhost:5219]"""
import json, sys, urllib.error, urllib.request
B=(sys.argv[1] if len(sys.argv)>1 else 'http://localhost:5219')+'/api'
def req(m, path, body=None, tok=None):
    r=urllib.request.Request(B+path, method=m, data=json.dumps(body).encode() if body is not None else None, headers={'Content-Type':'application/json', **({'Authorization':'Bearer '+tok} if tok else {})})
    try:
        with urllib.request.urlopen(r) as x: t=x.read().decode(); return x.status, (json.loads(t) if t else None)
    except urllib.error.HTTPError as e:
        t=e.read().decode(); return e.code, (json.loads(t) if t else None)
fails=0
def ok(c,msg):
    global fails; fails+=not c; print(('PASS ' if c else 'FAIL ')+msg)
s,j=req('POST','/auth/register',{'companyName':'Test Hafriyat','fullName':'Test Patron','phoneNumber':'05551110001','password':'Test1234!'})
if s!=200: s,j=req('POST','/auth/login',{'phoneNumber':'05551110001','password':'Test1234!'})
T=j['token']
def get(p): return req('GET',p,tok=T)[1]
def drv(name,ptype,amt,frm='2026-12-01',emp='Subcontractor',ot=False):
    s,d=req('POST','/drivers',{'fullName':name,'employmentType':emp,'initialRate':{'effectiveFrom':frm,'payType':ptype,'amount':amt,'overtimeEnabled':ot}},T); assert s==200,(s,d); return d
def post(p,b):
    s,r=req('POST',p,b,T); assert s==200,(p,s,r); return r
P='from=2026-12-01&to=2026-12-31'
s,mid=req('POST','/machines',{'name':'CAT 320','type':'Excavator','ownership':'Owned','meterType':'HourMeter','currentMeterReading':100},T); print('makine',s)
a=drv('Ahmet Kaya','Hourly',500)
w=[post('/worklogs',{'driverId':a,'externalMachine':'JCB','workDate':f'2026-12-{d:02}','workedHours':10}) for d in (3,4,5)]
e1=post('/expenses',{'driverId':a,'date':'2026-12-04','category':'Food','amount':600,'paymentMethod':'PaidByDriver'})
e2=post('/expenses',{'driverId':a,'date':'2026-12-05','category':'Parts','amount':9000,'paymentMethod':'CompanyCard'})
f1=post('/fuelentries',{'driverId':a,'machineId':mid,'date':'2026-12-05','fuelType':'Diesel','liters':10,'totalAmount':400,'paymentMethod':'PaidByDriver'})
f2=post('/fuelentries',{'driverId':a,'machineId':mid,'date':'2026-12-05','fuelType':'Diesel','liters':100,'totalAmount':5000,'paymentMethod':'StationAccount'})
av=post('/driverpayments',{'driverId':a,'date':'2026-12-10','type':'Advance','amount':1000,'method':'Cash'})
d=get(f'/settlements/due/{a}?{P}')
ok(d['netAmount']==15000,'15.000 puantaj + 1.000 cepten - 1.000 avans = 15.000 → '+str(d['netAmount']))
ok(d['companyPaidAmount']==14000 and d['companyPaidCount']==2,'şirketin ödediği 14.000 hesaba katılmaz')
base={'driverId':a,'from':'2026-12-01','to':'2026-12-31','expectedNetAmount':15000,'paidDate':'2026-12-22','method':'BankTransfer'}
s,r=req('POST','/settlements',{**base,'expectedNetAmount':14000},T); ok(s==400,'eski tutarla ödeme reddedilir: '+r['detail'])
s,r=req('POST','/settlements',{**base,'extraAmount':2000},T); ok(s==400,'sebepsiz ek ödeme reddedilir: '+r['detail'])
s,sid=req('POST','/settlements',{**base,'extraAmount':2000,'extraReason':'Hafta sonu nakliye yardımı'},T); ok(s==200,'2.000 ek ödemeyle kapatıldı')
x=get('/settlements/'+sid); ok(x['paidAmount']==17000 and x['extraReason']=='Hafta sonu nakliye yardımı' and len(x['items']['workLogs'])==3 and len(x['items']['reimbursements'])==2 and len(x['items']['payments'])==1,'detay: ele geçen 17.000, 3 puantaj, 2 cepten, 1 avans')
wl=get(f'/worklogs?driverId={a}&pageSize=50'); ok(all(i['isPaid'] for i in wl['page']['items']) and wl['summary']['unpaidCost']==0,'puantajlar Ödendi')
ok(get(f'/worklogs?driverId={a}&paid=false')['page']['totalCount']==0,'ödenmedi filtresi boş')
ex={i['id']:i['isPaid'] for i in get(f'/expenses?driverId={a}')['page']['items']}; ok(ex[e1] is True and ex[e2] is None,'cepten masraf ödendi, şirket kartı etiketsiz')
st=get(f'/reports/driver-statement?driverId={a}&{P}'); ok(st['balance']['closingBalance']==0,'ekstre bakiyesi 0 → '+str(st['balance']['closingBalance']))
s,r=req('POST','/settlements',{**base,'expectedNetAmount':0},T); ok(s==400,'ikinci kez ödenemez: '+r['detail'])
s,r=req('DELETE','/records/WorkLog/'+w[0],tok=T); ok(s==400,'ödenmiş puantaj silinemez')
s,r=req('PUT',f'/worklogs/{w[0]}/correct',{'driverId':a,'externalMachine':'JCB','workDate':'2026-12-03','workedHours':5,'reason':'x'},T); ok(s==400,'ödenmiş puantaj düzeltilemez: '+str(r.get('detail')))
s,r=req('POST','/records/approve',{'recordType':'WorkLog','ids':[w[0]],'approve':False},T); ok(s==400,'ödenmiş puantajın onayı kaldırılamaz')
s,r=req('DELETE','/driverpayments/'+av,tok=T); ok(s==400,'düşülmüş avans silinemez')
late=post('/worklogs',{'driverId':a,'externalMachine':'JCB','workDate':'2026-12-06','workedHours':2}); d=get(f'/settlements/due/{a}?{P}'); ok(d['netAmount']==1000,'sonradan girilen puantaj tek başına ödenecek → '+str(d['netAmount'])); req('DELETE','/records/WorkLog/'+late,tok=T)
rp=get(f'/settlements?{P}'); ok(rp['totalAmount']==18000 and rp['extraAmount']==2000 and rp['otherAmount']==1000,'rapor: 17.000 kapatma (2.000 ek) + 1.000 avans = 18.000')
s,_=req('DELETE','/settlements/'+sid,tok=T); ok(s==204,'geri alındı')
d=get(f'/settlements/due/{a}?{P}'); ok(d['netAmount']==15000,'geri alınca yine 15.000'); st=get(f'/reports/driver-statement?driverId={a}&{P}'); ok(st['balance']['closingBalance']==15000,'ekstre yine 15.000')
# aylık maaş
m=drv('Mehmet Aylık','Monthly',31000,emp='Employee')
d=get(f'/settlements/due/{m}?from=2026-12-01&to=2026-12-15'); ok(d['netAmount']==15000,'yarım ay maaş 15.000 → '+str(d['netAmount']))
s,sm=req('POST','/settlements',{'driverId':m,'from':'2026-12-01','to':'2026-12-15','expectedNetAmount':15000,'paidDate':'2026-12-15'},T); ok(s==200,'ilk yarı ödendi')
d=get(f'/settlements/due/{m}?{P}'); ok(d['netAmount']==16000 and d['alreadyPaidAmount']==15000,'ayın kalanı 16.000 → '+str(d['netAmount']))
s,_=req('POST','/settlements',{'driverId':m,'from':'2026-12-01','to':'2026-12-31','expectedNetAmount':16000,'paidDate':'2026-12-22'},T)
st=get(f'/reports/driver-statement?driverId={m}&{P}'); ok(st['balance']['closingBalance']==0,'maaşlının ekstresi 0')
# önceki dönem + avans fazlası + dönem sonrası avans
h=drv('Hasan Devreden','Daily',2000,frm='2026-11-01')
post('/worklogs',{'driverId':h,'externalMachine':'JCB','workDate':'2026-11-20','workedHours':8}); post('/worklogs',{'driverId':h,'externalMachine':'JCB','workDate':'2026-12-02','workedHours':8})
d=get(f'/settlements/due/{h}?{P}'); ok(d['netAmount']==2000 and d['previousNet']==2000 and not d['includesPrevious'],'önceki aydan 2.000 ayrı gösterilir')
d=get(f'/settlements/due/{h}?{P}&includePrevious=true'); ok(d['netAmount']==4000 and d['periodFrom']=='2026-11-20','öncekiler dahil 4.000')
post('/driverpayments',{'driverId':h,'date':'2026-12-05','type':'Advance','amount':500,'method':'Cash'})
q='from=2026-11-01&to=2026-11-30'; d=get(f'/settlements/due/{h}?{q}'); ok(d['netAmount']==2000 and d['laterDeductions']==500,'dönem sonrası avans varsayılan düşülmez')
d=get(f'/settlements/due/{h}?{q}&includeLater=true'); ok(d['netAmount']==1500,'istenirse düşülür')
z=drv('Veli Avanslı','Hourly',100); post('/worklogs',{'driverId':z,'externalMachine':'JCB','workDate':'2026-12-02','workedHours':10}); post('/driverpayments',{'driverId':z,'date':'2026-12-03','type':'Advance','amount':3000,'method':'Cash'})
s,r=req('POST','/settlements',{'driverId':z,'from':'2026-12-01','to':'2026-12-31','expectedNetAmount':-2000,'paidDate':'2026-12-22'},T); ok(s==400,'avans fazlası: '+r['detail'])
l=get(f'/settlements/due?{P}'); ok(l['totalDue']==17000 - 500,'liste toplamı 16.500 → '+str(l['totalDue'])); print([(x['driverName'],x['netAmount']) for x in l['drivers']])
# şirketler ayrı
import random
s,j2=req('POST','/auth/register',{'companyName':'Diğer','fullName':'Diğer','phoneNumber':'0555%07d'%random.randint(2000000,9999999),'password':'Test1234!'}); 
s,_=req('GET',f'/settlements/due/{a}?{P}',tok=j2['token']); ok(s==404,'başka şirket göremez')
print('HATA SAYISI',fails)
sys.exit(1 if fails else 0)
