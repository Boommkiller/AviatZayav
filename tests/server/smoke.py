"""Run from repo root after building Debug. Only loopback and temporary SQLite."""
import urllib.request as web, urllib.error as err, json, base64, tempfile, subprocess, time, threading, os, sys
from http.server import BaseHTTPRequestHandler,ThreadingHTTPServer
from pathlib import Path
flags={'A-104':True,'A-105':True,'A-106':False}
class Mock(BaseHTTPRequestHandler):
 def do_GET(self):
  key=self.path.split('/')[-2]
  flag=flags.get(key)
  self.send_response(503 if flag=='down' else 404 if flag=='unknown' else 200)
  self.send_header('Content-Type','application/json'); self.end_headers()
  self.wfile.write(json.dumps(dict(applicantId='other' if flag=='mismatch' else key,isStudent=flag if type(flag)==bool else None)).encode())
 def log_message(self,*args):pass
host=ThreadingHTTPServer(('127.0.0.1',0),Mock)
threading.Thread(target=host.serve_forever,daemon=True).start()
ui='--ui' in sys.argv
url='http://127.0.0.1:51888' if ui else 'http://127.0.0.1:51889'
def call(path,token='',data=None,status=200,method=None,raw=False):
 headers={'Authorization':'Bearer '+token}
 if isinstance(data,bytes):headers['Content-Type']='multipart/form-data; boundary=DEMO'
 elif data!=None:
  data=json.dumps(data).encode();headers['Content-Type']='application/json'
 try:
  with web.urlopen(web.Request(url+'/api/v1/'+path,data,headers,method=method),timeout=10) as res:
   val=res.read();code=res.status
 except err.HTTPError as ex:val=ex.read();code=ex.code
 assert code==status,(path,code,val[:300])
 return val if raw else json.loads(val)
def login(user):return call('auth/login',data=dict(login=user,password='test-1234'))['token']
def test():
 s,t,f,o=map(login,['student','staff','finance','other'])
 call('auth/login',data=dict(login='student',password='bad'),status=401)
 call('awards',s,status=403)
 assert len(call('services',s))==3
 assert call('me',s)['grades']
 board=call('dashboard',s)
 assert board['unread']==0 and set(board)=={'applications','payments','unread','registry'}
 call('news',s,status=404,raw=True)
 print('PASS login, roles, profile, dashboard')
 a=call('applications',s,dict(serviceId=2,reason='test'));p='applications/'+str(a['id'])
 call(p,o,status=404)
 for flag,code in [(False,403),('down',503),('mismatch',503),('unknown',503),(None,503)]:
  print("status:",flag)
  flags['A-104']=flag
  call(p+'/submit',s,a,code)
  assert call(p,s)['item']['state']=='Черновик'
 flags['A-104']=True
 print('PASS registry false, 503, mismatch, 404, null retain draft')
 a=call(p+'/submit',s,a)
 assert a['state']=='На доработке'
 a=call(p,s,dict(version=a['version'],serviceId=2,reason='fixed'),method='PATCH')
 png=base64.b64decode('iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mNk+A8AAQUBAScY42YAAAAASUVORK5CYII=')
 def upload(blob,code=200):
  body=b'--DEMO\r\nContent-Disposition: form-data; name="file"; filename="demo.png"\r\nContent-Type: image/png\r\n\r\n'+blob+b'\r\n--DEMO--\r\n'
  return call(p+'/documents?version='+str(a['version']),s,body,code)
 upload(b'invalid',400)
 a=upload(png)
 q='documents/'+str(a['documentId'])
 call(q,o,status=404);call(q,f,status=403)
 b=call(p+'/submit',s,a)
 assert b['check']=='Ручная проверка' and b['state']=='На рассмотрении',b
 call(p+'/submit',s,a,409)
 assert call(q,t,raw=True)==png
 assert call('applications?state='+web.quote('На рассмотрении'),t)[0]['check']==b['check']
 print('PASS wrong upload, replacement, manual fallback, ownership, stale submission')
 decision=dict(state='Одобрено',comment='test',amount=12500,start='2026-01-01',end='2026-02-28',version=b['version'])
 call(p+'/decision',s,decision,403);call(p+'/decision',t,decision);call(p+'/decision',t,decision,409)
 award=call('awards',f)[0];pay='awards/'+str(award['id'])+'/payments'
 flags['A-104']=False
 call(pay,f,dict(period='2026-01-01'),403);flags['A-104']=True
 call(pay,f,dict(period='2026-03-01'),400)
 one=call(pay,f,dict(period='2026-01-01'))
 call(pay,f,dict(period='2026-01-02'),409)
 call(pay,f,dict(period='2026-02-02'))
 confirm='payments/'+str(one['id'])+'/confirm'
 call(confirm,f,{});call(confirm,f,{},409)
 assert len(call('payments',s))==2 and not call('payments',o)
 n=call('notifications',s)
 for i in range(2):call('notifications/'+str(n[0]['id'])+'/read',s,{},method='PATCH')
 assert call('dashboard',s)['unread']==len(n)-1
 print('PASS approval, changed eligibility, payments, duplicate and unread count')
 a=call('applications',s,dict(serviceId=1,reason='test'))
 assert call('applications/'+str(a['id'])+'/submit',s,a)['check']=='Ведомость сверена'
 call('auth/logout',s,{});call('me',s,status=401)
 print('PASS grades and logout')
with tempfile.TemporaryDirectory() as tmp:
 env={k:v for k,v in os.environ.items() if not k.lower().startswith(('analysis__','registry__','connectionstrings__'))}
 env.update(Registry__Mode='Live',Registry__BaseUrl='http://127.0.0.1:'+str(host.server_port),DemoPassword='test-1234',Storage=tmp)
 if ui:env.update(AVIAT_SERVER=url,DemoPassword='Demo-2026!',Registry__Mode='Demo')
 proc=subprocess.Popen(['dotnet','server/Api/bin/Debug/net8.0/Api.dll','--urls',url],env=env,stdout=subprocess.DEVNULL)
 try:
  for i in range(70):
   if proc.poll()!=None:raise RuntimeError('startup')
   try:
    with web.urlopen(url+'/swagger/v1/swagger.json') as res:
     spec=json.load(res);print(len(spec['paths']),'OpenAPI paths')
     assert '/api/v1/news' not in spec['paths']
     if '--export' in sys.argv:Path('docs/server/openapi.json').write_text(json.dumps(spec,indent=2,ensure_ascii=False),encoding='utf8')
    break
   except err.URLError:time.sleep(.25)
  else:raise RuntimeError('API did not start')
  if ui:
   client=Path('client/bin/Debug/net8.0-windows/Permaviat.dll')
   if not client.exists():client=Path('../AviatClient')/client
   out=Path('Data/screens').resolve()
   out.mkdir(parents=True,exist_ok=True)
   subprocess.run(['dotnet',str(client),'--verify',str(out)],env=env,check=True,timeout=60)
   print('PASS WPF',out)
  else:test()
 finally:
  proc.terminate();proc.wait();host.shutdown()
