"""Hesap, giriş ve şirket bağlantısı senaryoları. BOŞ bir test veritabanına bağlı API'ye karşı çalıştırın.
API'yi RateLimiting__AuthPerMinute=1000 ile başlatın. Kullanım: python accounts_e2e.py [http://localhost:5219]"""
import base64, json, sys, urllib.error, urllib.request, uuid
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
k=uuid.uuid4().hex[:6]
def reg(name,mail,pw='Patron12!'): return req('POST','/auth/register',{'companyName':name,'fullName':name+' Patron','email':mail,'password':pw})
def login(who,pw): return req('POST','/auth/login',{'login':who,'password':pw})
def driver(tok,name,acc=None): return req('POST','/drivers',{'fullName':name,'employmentType':'Employee','account':acc},tok)
def check(tok,mail): return req('POST','/users/check-operator-email',{'email':mail},tok)[1].get('status')
def user(tok,mail): return next(u for u in req('GET','/users',tok=tok)[1] if u['email']==mail)

# Patron kaydı ve girişi
A,Bm,op=f'a{k}@test.local',f'b{k}@test.local',f'op{k}@test.local'
s,j=reg('Alfa '+k,A); ok(s==200 and j['user']['role']=='Owner' and j['user']['username'] is None,'patron e-posta ile kaydoldu'); TA=j['token']
s,j=reg('Kopya',A.upper()); ok(s==400,'aynı e-posta (büyük harfle) ikinci kez kaydolamaz: '+j['detail'])
s,j=reg('X','gecersiz'); ok(s==400,'geçersiz e-posta reddedilir')
s,j=reg('Beta '+k,Bm); TB=j['token']
ok(login(' '+A.upper()+' ','Patron12!')[0]==200,'patron e-posta ile girer')
ok(login(A,'yanlis')[0]==401,'yanlış şifre reddedilir')

# İlk patron operatör hesabı açar
uname=f'mehmet.{k}'
ok(check(TA,op)=='New','yeni e-posta: New')
s,j=driver(TA,'Mehmet Kaya',{'email':op,'username':uname}); ok(s==400,'yeni hesapta şifre zorunlu: '+j['detail'])
s,j=driver(TA,'Mehmet Kaya',{'email':op,'username':'a b','password':'Ilk1234'}); ok(s==400,'geçersiz kullanıcı adı reddedilir')
s,da=driver(TA,'Mehmet Kaya',{'email':op,'username':'Mehmet.'+k.upper(),'password':'Ilk1234'}); ok(s==200,'operatör hesabı açıldı')
s,o=login('MEHMET.'+k,'Ilk1234'); ok(s==200 and o['user']['role']=='Driver' and o['user']['driverId']==da and o['user']['mustChangePassword'],'operatör kullanıcı adıyla girer (büyük harf fark etmez)')
ok(login(op,'Ilk1234')[0]==401,'operatör e-posta ile giremez')
s,j=driver(TA,'Başka',{'email':f'z{k}@test.local','username':uname,'password':'Ilk1234'}); ok(s==400,'kullanıcı adı benzersiz: '+j['detail'])
s,j=driver(TA,'Tekrar',{'email':op}); ok(s==400,'aynı şirkete ikinci kez eklenemez: '+j['detail'])
ok(len(req('GET','/drivers',tok=TA)[1]['items'])==1,'hatalı denemeler operatör kartı bırakmadı')
ok(check(TA,Bm)=='NotAvailable' and driver(TA,'P',{'email':Bm})[0]==400,'patron e-postası operatör yapılamaz')
ok(reg('Op',op)[0]==400,'operatör e-postasıyla şirket açılamaz')
ok(req('POST','/auth/change-password',{'currentPassword':'Ilk1234','newPassword':'Kendi123'},o['token'])[0]==204,'operatör şifresini değiştirdi')

# Tek şirketteyken patron şifre sıfırlayabilir; yabancı patron hiçbir şey yapamaz
uid=user(TA,op)['id']
ok(req('POST',f'/users/{uid}/reset-password',{'newPassword':'Gasp1234'},TB)[0]==404,'başka patron şifre sıfırlayamaz')
ok(req('PUT',f'/users/{uid}',{'email':'x@x.co','username':'xxx','role':'Driver','isActive':False},TB)[0]==404,'başka patron hesabı düzenleyemez')
ok(user(TA,op)['isShared'] is False,'hesap henüz ortak değil')

# İkinci patron: yalnızca bağlantı
ok(check(TB,op)=='Existing','ikinci patronda: Existing')
s,j=driver(TB,'Mehmet K.',{'email':op,'username':'baska','password':'Gasp1234'}); ok(s==400,'ikinci patron şifre belirleyemez: '+j['detail'])
s,db=driver(TB,'Mehmet K.',{'email':op}); ok(s==200,'ikinci patron hesabı bağladı')
ok(login(uname,'Gasp1234')[0]==401,'operatörün şifresi değişmedi')
s,o=login(uname,'Kendi123'); ok(s==200 and o['user']['companyName']=='Alfa '+k and len(o['user']['companies'])==2,'aynı şifreyle girer, son kullandığı şirkette başlar, iki şirket görür')
TO=o['token']
for t,n in ((TA,'ilk'),(TB,'ikinci')):
    ok(req('POST',f'/users/{uid}/reset-password',{'newPassword':'Gasp1234'},t)[0]==400,n+' patron ortak hesabın şifresini sıfırlayamaz')
ok(req('PUT',f'/users/{uid}',{'email':f'n{k}@test.local','username':uname,'role':'Driver','isActive':True},TB)[0]==400,'ortak hesabın e-postası değiştirilemez')
u=user(TB,op); ok(u['isShared'] and u['fullName']=='Mehmet K.' and u['username']==uname,'her patron kendi kartındaki adı görür')

# Şirketler arası ayrım
def mails(t): return sorted(u['email'] for u in req('GET','/users',tok=t)[1])
ok(mails(TA)==sorted([A,op]) and mails(TB)==sorted([Bm,op]),'kullanıcı listesinde yalnızca kendi şirketinin hesapları var')
idb=next(c['id'] for c in o['user']['companies'] if c['name']=='Beta '+k)
s,x=req('POST','/auth/switch-company',{'companyId':idb},TO); ok(s==200 and x['user']['driverId']==db and x['user']['companyName']=='Beta '+k,'operatör ikinci şirkete geçti'); TOB=x['token']
s,m=req('POST','/machines',{'name':'CAT','type':'Excavator','ownership':'Owned','meterType':'HourMeter','currentMeterReading':1},TB)
s,w=req('POST','/worklogs',{'machineId':m,'workDate':'2026-12-20','workedHours':8},TOB); ok(s==200,'ikinci şirkete puantaj girdi '+(str(w) if s!=200 else ''))
ok(req('GET','/worklogs',tok=TB)[1]['page']['totalCount']==1 and req('GET','/worklogs',tok=TA)[1]['page']['totalCount']==0,'kayıt yalnızca ilgili patronda görünür')
ok(req('GET','/worklogs',tok=TO)[1]['page']['totalCount']==0,'operatör ilk şirkette diğer şirketin kaydını görmez')
ok(login(uname,'Kendi123')[1]['user']['companyName']=='Beta '+k,'sonraki girişte son şirket açılır')
ok(req('POST','/auth/switch-company',{'companyId':str(uuid.uuid4())},TO)[0]==403,'bağlı olmadığı şirkete geçemez')

# Pasife alma / silme yalnızca o şirketi etkiler
drv={'fullName':'Mehmet K.','employmentType':'Employee'}
ok(req('PUT',f'/drivers/{db}',{**drv,'isActive':False},TB)[0] in (200,204),'ikinci patron operatörü pasife aldı')
s,o=login(uname,'Kendi123'); ok(s==200 and [c['name'] for c in o['user']['companies']]==['Alfa '+k],'operatör yalnızca ilk şirkete girebilir')
ok(req('GET','/auth/me',tok=TOB)[0]==401,'pasif şirketin oturumu geçersiz')
ok(req('DELETE',f'/drivers/{db}',tok=TB)[0] in (200,204) and req('DELETE',f'/drivers/{da}',tok=TA)[0] in (200,204),'iki patron da operatörü sildi')
s,j=login(uname,'Kendi123'); ok(s==401,'şirketi kalmayan operatör giremez: '+j['detail'])
s,da2=driver(TA,'Mehmet Kaya',{'email':op}); ok(s==200 and login(uname,'Kendi123')[0]==200,'yeniden eklenince eski şifresiyle devam eder')
ok(req('POST',f'/users/{uid}/reset-password',{'newPassword':'Yeni1234'},TA)[0]==204 and login(uname,'Yeni1234')[0]==200,'tek şirketteyken patron şifre sıfırlayabilir')

# Yönetici hesabı ve kullanıcı düzenleme
mg=f'm{k}@test.local'
s,mid=req('POST','/users',{'fullName':'Yönetici','email':mg,'password':'Yonet123','role':'Manager'},TA); ok(s==200 and login(mg,'Yonet123')[1]['user']['role']=='Manager','yönetici e-posta ile girer')
TM=login(mg,'Yonet123')[1]['token']
ok(req('POST','/users',{'fullName':'Y2','email':f'y{k}@test.local','password':'Yonet123','role':'Manager'},TM)[0]==403,'yönetici başka yönetici açamaz')
ok(req('POST',f"/users/{user(TA,A)['id']}/reset-password",{'newPassword':'Gasp1234'},TM)[0]==403,'yönetici patronun şifresini sıfırlayamaz')
ok(req('POST','/users/check-operator-email',{'email':op},login(uname,'Yeni1234')[1]['token'])[0]==403,'operatör e-posta sorgulayamaz')
ok(req('PUT',f'/users/{uid}',{'email':op,'username':'usta.'+k,'role':'Driver','isActive':True},TA)[0]==204 and login('usta.'+k,'Yeni1234')[0]==200,'patron kullanıcı adını değiştirebilir')
ok(req('PUT',f'/users/{mid}',{'fullName':'Yönetici','email':A,'role':'Manager','isActive':True},TA)[0]==400,'başkasının e-postasına geçilemez')
print('\nHATA:' if fails else '\nTümü geçti', fails or '')
sys.exit(1 if fails else 0)
