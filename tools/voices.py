"""The radio's voices (RSG-T324). voices.py create | say [limit]: makes the chosen ElevenLabs voices permanent, then speaks every campaign line not yet in Assets/Resources/Voices. Working files go to the folder in STARGYRE_VOICES."""
import json,os,sys,re,hashlib,subprocess,urllib.request,urllib.error,time
from concurrent.futures import ThreadPoolExecutor
O=os.environ.get("STARGYRE_VOICES","D:/Projects/MindAttic.worktrees/.scratch/RSG-voices").rstrip("/")+"/"; G=os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))),"Assets","Resources","")
P=json.load(open(os.path.join(os.environ['APPDATA'],'MindAttic','LLM','providers.json'),encoding='utf-8-sig')); P=P.get('providers',P)['elevenlabs']
K=P.get('apiKey') or P['apiKeys'][0]; K=K if isinstance(K,str) else K.get('apiKey') or K.get('key')
picks=dict(varga=3,holt=3,dray=3,signal=2,aren=1,machine=1,osk=3,shepherd=1,ide=3,roon=1,wick=1,mimic=2)
who=dict(tolly='varga',bight='holt',krill='dray',voice='signal',jory='aren',works='machine',osk='osk',lull='shepherd',ide='ide',roon='roon',wick='wick',lullaby='mimic')
def call(url,body,raw=False):
    for t in range(6):
        try:
            r=urllib.request.urlopen(urllib.request.Request(url,data=json.dumps(body).encode(),headers={'Content-Type':'application/json','xi-api-key':K}),timeout=180)
            return r.read() if raw else json.load(r)
        except urllib.error.HTTPError as e:
            x=e.read().decode('utf-8','replace')[:300]
            if e.code in (429,500,502,503): time.sleep(4+6*t); continue
            raise SystemExit(f'{e.code} {x}')
    raise RuntimeError('gave up')
V=O+'voices.json'; made=json.load(open(V)) if os.path.exists(V) else {}
if sys.argv[1]=='create':
    cast=json.load(open(O+'cast.json'))
    for n,i in picks.items():
        if n in made: continue
        g=json.load(open(f'{O}{n}-eleven.json'))[i-1]
        made[n]=call('https://api.elevenlabs.io/v1/text-to-voice',{'voice_name':n.capitalize(),'voice_description':cast[n]['description'][:900],'generated_voice_id':g})['voice_id']
        json.dump(made,open(V,'w'),indent=1); print('made',n)
if sys.argv[1]=='say':
    s=json.load(open(G+'Story/campaign.json',encoding='utf-8')); jobs={}
    for st in s['stages']:
        for l in st['lines']:
            h=hashlib.md5((l['speaker']+'|'+l['text']).encode('utf-8')).hexdigest()[:12]; jobs[h]=(l['speaker'],l['text'])
    os.makedirs(G+'Voices',exist_ok=True)
    todo=[(h,*x) for h,x in jobs.items() if not os.path.exists(f'{G}Voices/{h}.ogg')]
    if len(sys.argv)>2: todo=todo[:int(sys.argv[2])]
    print(len(jobs),'lines',len(todo),'to do',sum(len(t[2]) for t in todo),'characters',flush=True)
    def one(j):
        h,sp,t=j
        if sp=='works': t=re.sub(r'(^|[.?:] )([a-z])',lambda m:m[1]+m[2].upper(),t.lower())
        t=t.replace('MERIDIAN','Meridian').replace('KESTREL','Kestrel').replace('CORMORANT','Cormorant')
        try: a=call(f'https://api.elevenlabs.io/v1/text-to-speech/{made[who[sp]]}?output_format=mp3_44100_128',{'text':t,'model_id':'eleven_v3','voice_settings':{'stability':0.5,'similarity_boost':0.8}},True)
        except Exception as e: return f'{h} {e}'
        m=f'{O}raw/{h}.mp3'; os.makedirs(O+'raw',exist_ok=True); open(m,'wb').write(a)
        # Silence off both ends, one loudness for all, small mono files.
        f='silenceremove=start_periods=1:start_threshold=-45dB,areverse,silenceremove=start_periods=1:start_threshold=-45dB,areverse,loudnorm=I=-18:TP=-2:LRA=9'
        r=subprocess.run(['ffmpeg','-y','-loglevel','error','-i',m,'-af',f,'-ac','1','-ar','32000','-c:a','libvorbis','-q:a','3',f'{G}Voices/{h}.ogg'],capture_output=True,text=True)
        return r.stderr[:200] or None
    with ThreadPoolExecutor(4) as x:
        for n,e in enumerate(x.map(one,todo)):
            if e: print(e,flush=True)
            if n%100==99: print(n+1,flush=True)
    d=G+'Voices'; print('files',len(os.listdir(d)),round(sum(os.path.getsize(d+'/'+f) for f in os.listdir(d))/1e6,1),'MB')
