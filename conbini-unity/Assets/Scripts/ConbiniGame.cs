using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Conbini
{
    // V0.1 migration: gameplay is native C#, independent of the old Babylon page.
    public sealed class ConbiniGame : MonoBehaviour
    {
        [Header("Optional imported prefabs (+Z forward, metres)")]
        public GameObject playerPrefab, workerPrefab;
        public GameObject[] customerPrefabs;
        public GameObject milkPrefab, iceCreamPrefab;
        public GameObject shelfPrefab, freezerPrefab, registerPrefab, wallPrefab, floorPrefab, basketPrefab, cartPrefab;
        public Texture2D uiGreen, uiGray;
        public AudioClip pickSound, stockSound, saleSound, upgradeSound;
        private AudioSource feedback;
        private AudioClip transferSound;
        private bool muted;
        private Texture2D panelTexture;
        public float importedFacingOffset;
        public Material runtimeMaterialReference;
        private readonly Vector2[] sources = { new(2,3), new(2,7) };
        private readonly Vector2[] shelves = { new(6,3), new(6,7) };
        private readonly Vector2 register = new(9,5), entrance = new(10.6f,10.4f);
        private readonly Vector2[] queuePoints = { new(8.9f,6.1f),new(8.9f,6.82f),new(8.9f,7.54f),new(8.9f,8.26f),new(8.9f,8.98f),new(8.1f,8.98f),new(7.3f,8.98f),new(6.5f,8.98f) };
        private readonly List<Rect> obstacles = new();
        private readonly List<Actor> customers = new();
        private readonly Dictionary<string, Material> materials = new();
        private readonly GameObject[] stations = new GameObject[2];
        private readonly GameObject[,] slots = new GameObject[2,StoreState.ShelfCapacity];
        private readonly int[] workerBag = new int[2];
        private Actor player, worker;
        private Camera cam;
        private StoreState state;
        private float spawnClock, transferClock, workerClock, cashClock, resetClock;
        private int order;
        private bool dragging, touchInput;
        private Vector2 anchor, pointer, dragMovement;
        private Vector3 cameraFollowVelocity;
        private Texture2D joystickCircle;
        private float JoystickRadius => Mathf.Max(32f, 60f*UIScale);
        private static readonly Vector3 CameraOffset = new(15f,20f,15f);
        private GameObject world;
        private string cashText = "";
        private enum Mode { Browse, Queue, Celebrate, Exit }
        private sealed class Actor
        {
            public GameObject root, visual, carry;
            public Transform[] limbs;
            public Animator animator;
            public Vector2 position, goal;
            public Queue<Vector2> route = new();
            public int want, order, product = -1, shown0=-1, shown1=-1;
            public Mode mode;
            public float phase, jump, retry;
            public bool moving;
        }
        private void Awake()
        {
            state = StoreState.Load();
            world = new GameObject("Generated Store");
            feedback=gameObject.AddComponent<AudioSource>();feedback.playOnAwake=false;feedback.spatialBlend=0;feedback.volume=.38f;
            muted=PlayerPrefs.GetInt("ConbiniMute",0)!=0;
            BuildStore();
            player = MakeActor("Player", new(5,6), "#319E76", playerPrefab, 0);
            worker = MakeActor("Restocker", new(3.6f,4.7f), "#E9AA56", workerPrefab, 1);
            worker.root.SetActive(state.worker);
            ApplyStock();
            UpdateCamera(true);
        }
        private static Color C(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }
        private Material Mat(string hex)
        {
            if (materials.TryGetValue(hex, out var m)) return m;
            var shader = Shader.Find(GraphicsSettings.currentRenderPipeline == null ? "Standard" : "Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            m = runtimeMaterialReference != null ? new Material(runtimeMaterialReference) : new Material(shader);
            m.color = C(hex);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", .27f);
            materials.Add(hex,m); return m;
        }
        private static GameObject Group(string name, Transform parent, Vector3 local)
        {
            var g = new GameObject(name);
            g.transform.SetParent(parent,false); g.transform.localPosition=local; return g;
        }
        private GameObject Shape(PrimitiveType type, Transform parent, string name, Vector3 pos, Vector3 size, string hex)
        {
            var g = GameObject.CreatePrimitive(type); g.name = name;
            g.transform.SetParent(parent,false); g.transform.localPosition=pos; g.transform.localScale=size;
            g.GetComponent<Renderer>().sharedMaterial = Mat(hex);
            var collider = g.GetComponent<Collider>(); if(collider) Destroy(collider);
            return g;
        }
        private GameObject Box(Transform p, string n, float x,float y,float z,float w,float h,float d,string color)
            => Shape(PrimitiveType.Cube,p,n,new(x,y,z),new(w,h,d),color);
        private GameObject Ball(Transform p,string n,Vector3 pos,Vector3 size,string color)
            => Shape(PrimitiveType.Sphere,p,n,pos,size,color);
        private GameObject Place(GameObject prefab,Transform parent,Vector3 pos,float yaw=0)
        {
            var g=Instantiate(prefab,parent,false);g.transform.localPosition=pos;g.transform.localRotation=Quaternion.Euler(0,yaw,0);return g;
        }
        private void Sound(AudioClip clip){if(!muted&&feedback!=null&&clip!=null)feedback.PlayOneShot(clip);}
        private void BuildStore()
        {
            var t=world.transform;
            Box(t,"Foundation",5.5f,-.23f,5.5f,11.5f,.45f,11.5f,"#B7D8C6");
            for(int x=0;x<11;x++) for(int z=0;z<11;z++)
                if(floorPrefab!=null)Place(floorPrefab,t,new(x+.5f,-.025f,z+.5f));
                else Box(t,"Floor tile",x+.5f,0,z+.5f,.99f,.035f,.99f,(x+z)%2==0?"#FFF2DF":"#F0E4CF");
            if(wallPrefab!=null){
                for(int j=0;j<10;j++){Place(wallPrefab,t,new(.55f+j*1.1f,0,.08f));Place(wallPrefab,t,new(.08f,0,.55f+j*1.1f),90);}
            }else{
                Box(t,"Back wall",5.5f,.57f,.08f,11,1.14f,.18f,"#FFF8E8");
                Box(t,"Side wall",.08f,.57f,5.5f,.18f,1.14f,11,"#FFF8E8");
            }
            Box(t,"Wall trim",5.5f,1.1f,.12f,11,.10f,.20f,"#56B28D");
            Box(t,"Wall trim",.12f,1.1f,5.5f,.20f,.10f,11,"#56B28D");
            // Equipment kept outside the walkable grid; no new movement obstacles.
            if(basketPrefab!=null)for(int i=0;i<3;i++)Place(basketPrefab,t,new(11.12f,.02f,9.2f+i*.40f));
            if(cartPrefab!=null)for(int i=0;i<2;i++)Place(cartPrefab,t,new(11.17f,.02f,7.7f+i*.75f),90);
            Box(t,"Welcome mat",10.3f,.045f,10.3f,1.15f,.035f,1.15f,"#80C4A5");
            for(int i=0;i<2;i++) BuildStation(i);
            Zone(t,register,"#EFC682");
            if(registerPrefab!=null)Place(registerPrefab,t,new(9.8f,0,5.075f));
            else{
                Box(t,"Checkout",9.8f,.52f,5,1.17f,1.04f,1.49f,"#5AAA8D");
                Box(t,"Checkout top",9.8f,1.08f,5,1.22f,.15f,1.54f,"#FFF5DD");
                Box(t,"POS",9.8f,1.33f,4.68f,.49f,.42f,.35f,"#3D5255");
                Box(t,"POS screen",9.8f,1.36f,4.88f,.38f,.24f,.04f,"#B2E8CF");
            }
            cam=new GameObject("Store Camera").AddComponent<Camera>(); cam.tag="MainCamera";
            cam.orthographic=true; cam.clearFlags=CameraClearFlags.SolidColor; cam.backgroundColor=C("#D8EADF");
            cam.transform.position=new(20.5f,20,20.5f); cam.transform.LookAt(new Vector3(5.5f,0,5.5f));
            cam.nearClipPlane=.1f;cam.farClipPlane=100;cam.allowMSAA=true;
            cam.gameObject.AddComponent<AudioListener>();
            var light=new GameObject("Sun").AddComponent<Light>(); light.type=LightType.Directional;
            light.transform.rotation=Quaternion.Euler(50,-35,0);light.color=C("#FFF2DB");light.intensity=1.25f;light.shadows=LightShadows.Soft;light.shadowStrength=.78f;light.shadowBias=.06f;
            RenderSettings.ambientMode=AmbientMode.Trilight;RenderSettings.ambientSkyColor=C("#DCE8E1");RenderSettings.ambientEquatorColor=C("#B5C9BD");RenderSettings.ambientGroundColor=C("#8FA99B");
            RebuildObstacles();
        }
        private void Zone(Transform p, Vector2 at, string color)
            => Box(p,"Interaction zone",at.x,.045f,at.y,1.32f,.028f,1.32f,color);
        private void BuildStation(int i)
        {
            var g=stations[i]=Group(i==0?"Milk station":"Ice cream station",world.transform,Vector3.zero); var t=g.transform;
            var s=sources[i];var h=shelves[i];float sz=s.y-1.17f,z=h.y-1.15f;
            Zone(t,s,"#A3D4AB");Zone(t,h,"#A3D4AB");
            Box(t,"Crate",s.x,.37f,sz,1.35f,.74f,.8f,"#C79A6C");
            for(int k=0;k<4;k++) Product(t,new(s.x-.39f+k*.26f,.9f,sz),i,1);
            if(i==0&&shelfPrefab!=null){
                Place(shelfPrefab,t,new(h.x,0,z));
                for(int n=0;n<12;n++)slots[i,n]=Product(t,new(h.x-.6f+(n%4)*.4f,.36f+(n/4)*.48f,z+.20f),i,1);
            }else if(i==1&&freezerPrefab!=null){
                Place(freezerPrefab,t,new(h.x,0,z));
                for(int n=0;n<12;n++)slots[i,n]=Product(t,new(h.x-.66f+(n%4)*.44f,.91f,z-.23f+(n/4)*.23f),i,.73f);
            }else{
                Box(t,"Shelf back",h.x,.81f,z-.33f,1.85f,1.62f,.12f,i==0?"#62AE8C":"#93CFE0");
                for(int k=0;k<3;k++)Box(t,"Shelf level",h.x,.16f+k*.48f,z,1.85f,.12f,.8f,"#FFF4DC");
                foreach(float x in new[]{h.x-.86f,h.x+.86f})Box(t,"Shelf end",x,.82f,z,.13f,1.64f,.8f,"#61AD91");
                for(int n=0;n<12;n++)slots[i,n]=Product(t,new(h.x-.6f+(n%4)*.4f,.42f+(n/4)*.48f,z+.06f),i,1);
            }
        }
        private GameObject Product(Transform p,Vector3 pos,int i,float scale)
        {
            var g=Group(i==0?"Milk":"Ice cream",p,pos);var prefab=i==0?milkPrefab:iceCreamPrefab;
            if(prefab!=null) Instantiate(prefab,g.transform,false);
            else if(i==0){
                Box(g.transform,"Carton",0,0,0,.24f,.32f,.21f,"#F9FCF8");
                Box(g.transform,"Blue band",0,-.055f,0,.246f,.13f,.216f,"#72B5DA");
                Box(g.transform,"Cap",0,.18f,0,.10f,.06f,.10f,"#4C99CB");
            }else{
                Box(g.transform,"Tub",0,0,0,.28f,.22f,.23f,"#F7C4CD");
                Box(g.transform,"Lid",0,.13f,0,.30f,.055f,.25f,"#FFF1E7");
            }
            g.transform.localScale=Vector3.one*scale;return g;
        }
        private Actor MakeActor(string name,Vector2 at,string shirt,GameObject prefab,int variant)
        {
            var a=new Actor{root=Group(name,world.transform,new(at.x,.04f,at.y)),position=at};
            a.visual=Group("Visual",a.root.transform,Vector3.zero);var t=a.visual.transform;
            if(prefab!=null){
                var model=Instantiate(prefab,t,false);model.transform.localRotation=Quaternion.Euler(0,importedFacingOffset,0);
                a.animator=model.GetComponentInChildren<Animator>();if(a.animator)a.animator.applyRootMotion=false;
            }else{
                var skin=new[]{"#EABF95","#E5AD87","#C99370","#F2CBA7"}[variant%4];
                var hair=new[]{"#503D35","#302E32","#78533A","#47332D"}[variant%4];
                Ball(t,"Body",new(0,.58f,0),new(.46f,.55f,.34f),shirt);
                Ball(t,"Head",new(0,1.03f,0),new(.54f,.52f,.49f),skin);
                Ball(t,"Hair",new(0,1.18f,-.035f),new(.55f,.25f,.49f),hair);
                if(name=="Player"||name=="Restocker"){
                    Ball(t,"Cap",new(0,1.22f,0),new(.57f,.19f,.51f),shirt);
                    Box(t,"Cap brim",0,1.18f,.21f,.43f,.06f,.23f,shirt);
                }
                a.limbs=new Transform[4];
                for(int k=0;k<2;k++){
                    float sign=k==0?-1:1;
                    var leg=Group("Leg pivot",t,new(sign*.13f,.39f,0));a.limbs[k]=leg.transform;
                    Ball(leg.transform,"Leg",new(0,-.15f,0),new(.19f,.35f,.20f),"#47586A");
                    Ball(leg.transform,"Shoe",new(0,-.30f,.055f),new(.21f,.13f,.29f),"#334344");
                    var arm=Group("Arm pivot",t,new(sign*.25f,.78f,0));a.limbs[k+2]=arm.transform;
                    Ball(arm.transform,"Sleeve",new(0,-.09f,0),new(.16f,.23f,.17f),shirt);
                    Ball(arm.transform,"Hand",new(0,-.24f,0),new(.13f,.16f,.14f),skin);
                    Ball(t,"Eye",new(sign*.10f,1.06f,.222f),new(.042f,.055f,.028f),"#3B3030");
                }
            }
            a.carry=Group("Carry attachment",t,new(0,.67f,.34f));
            return a;
        }
        private void SetCarried(Actor a,int n0,int n1)
        {
            if(a.shown0==n0&&a.shown1==n1)return;
            a.shown0=n0;a.shown1=n1;
            for(int i=a.carry.transform.childCount-1;i>=0;i--)Destroy(a.carry.transform.GetChild(i).gameObject);
            int k=0;for(int i=0;i<2;i++)for(int j=0;j<(i==0?n0:n1);j++,k++)
                Product(a.carry.transform,new((k%2==0?-.12f:.12f),Mathf.Floor(k/2f)*.23f,0),i,.85f);
        }
        private void ApplyStock()
        {
            for(int i=0;i<2;i++){
                stations[i].SetActive(i==0||state.expand);
                for(int n=0;n<12;n++)slots[i,n].SetActive(n<state.stock[i]);
            }
            worker.root.SetActive(state.worker);
        }
        private void RebuildObstacles()
        {
            obstacles.Clear();
            for(int i=0;i<(state.expand?2:1);i++){
                obstacles.Add(new Rect(sources[i].x-.675f,sources[i].y-1.57f,1.35f,.8f));
                obstacles.Add(new Rect(shelves[i].x-.925f,shelves[i].y-1.55f,1.85f,.8f));
            }
            obstacles.Add(new Rect(9.215f,4.33f,1.17f,1.49f));
            foreach(var a in customers) { a.route.Clear(); RelocateIfBlocked(a); }
            if(worker!=null){worker.route.Clear();RelocateIfBlocked(worker);}
            if(player!=null)RelocateIfBlocked(player);
        }
        private void RelocateIfBlocked(Actor a)
        {
            if(Clear(a.position))return;
            float best=float.PositiveInfinity;Vector2 chosen=new(5,6);
            for(int k=0;k<441;k++){var p=Cell(k);float d=(p-a.position).sqrMagnitude;if(Clear(p)&&d<best){best=d;chosen=p;}}
            a.position=chosen;
        }
        private bool Clear(Vector2 p)
        {
            if(p.x<.45f||p.x>10.65f||p.y<.45f||p.y>10.65f)return false;
            foreach(var r in obstacles)if(p.x>r.xMin-.17f&&p.x<r.xMax+.17f&&p.y>r.yMin-.17f&&p.y<r.yMax+.17f)return false;
            return true;
        }
        private bool LineClear(Vector2 a,Vector2 b)
        {
            int n=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.15f));
            for(int i=1;i<=n;i++)if(!Clear(Vector2.Lerp(a,b,i/(float)n)))return false;
            return true;
        }
        private static Vector2 Cell(int k)=>new(.5f+(k%21)*.5f,.5f+(k/21)*.5f);
        private Queue<Vector2> FindRoute(Vector2 start,Vector2 end)
        {
            var result=new Queue<Vector2>();if(LineClear(start,end)){result.Enqueue(end);return result;}
            const int n=441;var prev=new int[n];Array.Fill(prev,-2);
            var open=new Queue<int>();
            for(int k=0;k<n;k++){var p=Cell(k);if(Vector2.Distance(start,p)<=.8f&&Clear(p)&&LineClear(start,p)){open.Enqueue(k);prev[k]=-1;}}
            int found=-1;
            while(open.Count>0){
                int k=open.Dequeue();var p=Cell(k);if(LineClear(p,end)){found=k;break;}
                int x=k%21,y=k/21;
                foreach(int j in new[]{x>0?k-1:-1,x<20?k+1:-1,y>0?k-21:-1,y<20?k+21:-1}){
                    if(j<0||prev[j]!=-2||!Clear(Cell(j))||!LineClear(p,Cell(j)))continue;
                    prev[j]=k;open.Enqueue(j);
                }
            }
            if(found==-1)return result;
            var stack=new Stack<Vector2>();for(int k=found;k>=0;k=prev[k])stack.Push(Cell(k));
            foreach(var p in stack)result.Enqueue(p);result.Enqueue(end);return result;
        }
        private void Step(Actor a,Vector2 delta)
        {
            var old=a.position;var next=old+delta;
            if(Clear(next))a.position=next;
            else{
                var x=new Vector2(next.x,old.y);if(Clear(x))a.position=x;
                var z=new Vector2(a.position.x,next.y);if(Clear(z))a.position=z;
            }
            var d=a.position-old;if(d.sqrMagnitude<.0000001f)return;
            a.moving=true;a.phase+=d.magnitude*7;
            var rot=Quaternion.LookRotation(new Vector3(d.x,0,d.y));
            a.root.transform.rotation=Quaternion.Slerp(a.root.transform.rotation,rot,Mathf.Min(1,Time.deltaTime*16));
        }
        private bool Move(Actor a,Vector2 goal,float speed,float dt)
        {
            if(Vector2.Distance(a.position,goal)<.10f)return true;
            if(LineClear(a.position,goal)){a.route.Clear();Step(a,Vector2.ClampMagnitude(goal-a.position,speed*dt));return Vector2.Distance(a.position,goal)<.12f;}
            a.retry-=dt;
            if(Vector2.Distance(a.goal,goal)>.1f||(a.route.Count==0&&a.retry<=0)){
                a.goal=goal;a.route=FindRoute(a.position,goal);a.retry=.3f;
            }
            while(a.route.Count>0&&Vector2.Distance(a.position,a.route.Peek())<.08f)a.route.Dequeue();
            if(a.route.Count>0)Step(a,Vector2.ClampMagnitude(a.route.Peek()-a.position,speed*dt));
            return Vector2.Distance(a.position,goal)<.12f;
        }
        private static bool Near(Actor a,Vector2 p,float r=.85f)=>Vector2.Distance(a.position,p)<r;
        private bool Transfer(Actor a,int[] bag,int cap)
        {
            for(int i=0;i<(state.expand?2:1);i++){
                if(Near(a,sources[i])&&state.Pick(i,bag,cap)){transferSound=pickSound;return true;}
                if(Near(a,shelves[i])&&state.Restock(i,bag)){transferSound=stockSound;return true;}
            }
            return false;
        }
        private void Spawn()
        {
            var prefab=customerPrefabs!=null&&customerPrefabs.Length>0?customerPrefabs[order%customerPrefabs.Length]:null;
            var a=MakeActor("Customer "+order,entrance,new[]{"#E39A5D","#919FDC","#DA8895","#83B4A8"}[order%4],prefab,order);
            a.want=state.expand&&UnityEngine.Random.value<.5f?1:0;a.order=order++;customers.Add(a);
        }
        private void Sell(Actor a)
        {
            int product=a.product;state.Sell(product);a.product=-1;a.mode=Mode.Celebrate;a.jump=.48f;
            cashText="+¥"+StoreState.Prices[product];cashClock=1.1f;state.Save();Sound(saleSound);
        }
        private void Update()
        {
            float dt=Mathf.Min(Time.deltaTime,.05f);if(dt<=0)return;
            player.moving=false;worker.moving=false;
            foreach(var a in customers)a.moving=false;
            var input=ReadMovement();
            var right=cam.transform.right;var forward=cam.transform.forward;var flat=new Vector2(forward.x,forward.z).normalized;
            var dir=new Vector2(right.x,right.z).normalized*input.x+flat*input.y;
            Step(player,Vector2.ClampMagnitude(dir,1)*(3.4f+state.speed*.52f)*dt);
            var queue=customers.FindAll(a=>a.mode==Mode.Queue);queue.Sort((a,b)=>a.order.CompareTo(b.order));
            transferClock+=dt;
            if(transferClock>=.19f){
                transferClock=0;if(Transfer(player,state.bag,state.cap)){state.Save();Sound(transferSound);}
                if(queue.Count>0&&Near(player,register,.9f)&&Near(queue[0],queuePoints[0],.35f)){Sell(queue[0]);queue.RemoveAt(0);}
            }
            spawnClock+=dt;if(spawnClock>=2.3f&&customers.Count<8){spawnClock=0;Spawn();}
            for(int j=customers.Count-1;j>=0;j--){
                var a=customers[j];
                switch(a.mode){
                    case Mode.Browse:
                        if(Move(a,shelves[a.want]+new Vector2(.55f,.52f),2,dt)){
                            if(state.Take(a.want)){a.product=a.want;a.mode=Mode.Queue;a.order=order++;state.Save();}
                            else if(state.expand&&state.stock[1-a.want]>0)a.want=1-a.want;
                        }break;
                    case Mode.Queue:
                        int k=queue.IndexOf(a);if(k>=0)Move(a,queuePoints[Mathf.Min(k,queuePoints.Length-1)],2,dt);break;
                    case Mode.Celebrate:
                        a.jump-=dt;if(a.jump<=0)a.mode=Mode.Exit;break;
                    case Mode.Exit:
                        if(Move(a,entrance,2.7f,dt)){Destroy(a.root);customers.RemoveAt(j);}break;
                }
            }
            if(state.worker){
                int i=StoreState.Total(workerBag)>0?(workerBag[0]>0?0:1):(state.expand&&state.stock[1]<state.stock[0]?1:0);
                bool carrying=StoreState.Total(workerBag)>0;
                if(!carrying&&state.stock[i]>=10)Move(worker,new(3.6f,4.7f),2.6f,dt);
                else if(Move(worker,carrying?shelves[i]:sources[i],2.6f,dt)){
                    workerClock+=dt;if(workerClock>.2f){workerClock=0;
                        if(carrying){if(state.Restock(i,workerBag))state.Save();else workerBag[i]=0;}
                        else workerBag[i]=Mathf.Min(5,12-state.stock[i]);
                    }
                }
            }
            SetCarried(player,state.bag[0],state.bag[1]);SetCarried(worker,workerBag[0],workerBag[1]);
            Animate(player);Animate(worker);
            foreach(var a in customers){SetCarried(a,a.product==0?1:0,a.product==1?1:0);Animate(a);}
            ApplyStock();cashClock-=dt;resetClock-=dt;
        }
        private void LateUpdate() { UpdateCamera(false); }
        private void UpdateCamera(bool snap)
        {
            if(cam==null||player==null)return;
            cam.orthographicSize=Mathf.Max(4.8f,5.4f/Mathf.Max(.1f,cam.aspect));
            var target=new Vector3(player.position.x,.35f,player.position.y)+CameraOffset;
            cam.transform.position=snap?target:Vector3.SmoothDamp(cam.transform.position,target,ref cameraFollowVelocity,.12f,Mathf.Infinity,Time.unscaledDeltaTime);
        }
        private void Animate(Actor a)
        {
            a.root.transform.position=new(a.position.x,.04f,a.position.y);
            float jump=a.mode==Mode.Celebrate?Mathf.Sin(Mathf.Clamp01(a.jump/.48f)*Mathf.PI)*.47f:0;
            bool carry=a.shown0+a.shown1>0;
            float swing=a.moving?Mathf.Sin(a.phase)*32:0;
            a.visual.transform.localPosition=new(0,jump+(a.moving?Mathf.Abs(Mathf.Sin(a.phase))*.035f:0),0);
            if(a.limbs!=null)for(int i=0;i<4;i++){
                float angle=i<2?swing*(i==0?1:-1):(carry?-62:-swing*(i==2?1:-1));
                a.limbs[i].localRotation=Quaternion.Slerp(a.limbs[i].localRotation,Quaternion.Euler(angle,0,0),Mathf.Min(1,Time.deltaTime*15));
            }
            if(a.animator)foreach(var p in a.animator.parameters){
                if(p.name=="Speed"&&p.type==AnimatorControllerParameterType.Float)a.animator.SetFloat(p.name,a.moving?1:0);
                if(p.name=="Carry"&&p.type==AnimatorControllerParameterType.Bool)a.animator.SetBool(p.name,carry);
            }
        }
        private float UIScale=>Mathf.Min(Screen.width/850f,Screen.height/580f);
        private float UIW=>Screen.width/UIScale;
        private float UIH=>Screen.height/UIScale;
        private Vector2 ReadMovement()
        {
            Vector2 keys=Vector2.zero;bool pressed=false,down=false,up=false;Vector2 pos=pointer;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;if(k!=null)keys=new((k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0),(k.wKey.isPressed||k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed||k.downArrowKey.isPressed?1:0));
            var touch=Touchscreen.current?.primaryTouch;
            if(touch!=null&&(touch.press.isPressed||touch.press.wasReleasedThisFrame||touchInput)){
                pressed=touch.press.isPressed;down=touch.press.wasPressedThisFrame;up=touch.press.wasReleasedThisFrame;pos=touch.position.ReadValue();touchInput=pressed;
            }else if(Mouse.current!=null){
                var m=Mouse.current;pressed=m.leftButton.isPressed;down=m.leftButton.wasPressedThisFrame;up=m.leftButton.wasReleasedThisFrame;pos=m.position.ReadValue();
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            keys=new((Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0),(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow)?1:0)-(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow)?1:0));
            if(Input.touchCount>0){var t=Input.GetTouch(0);pos=t.position;down=t.phase==TouchPhase.Began;up=t.phase==TouchPhase.Ended||t.phase==TouchPhase.Canceled;pressed=!up;touchInput=pressed;}
            else if(touchInput){up=true;touchInput=false;}
            else{pos=Input.mousePosition;pressed=Input.GetMouseButton(0);down=Input.GetMouseButtonDown(0);up=Input.GetMouseButtonUp(0);}
#endif
            pointer=pos;
            Vector2 ui=new(pos.x/UIScale,(Screen.height-pos.y)/UIScale);
            if(down){
                if(ui.y>UIH-77){int i=Mathf.Clamp(Mathf.FloorToInt(ui.x/(UIW/4)),0,3);if(state.Buy(i)){RebuildObstacles();state.Save();Sound(upgradeSound);}}
                else if(ui.y<48&&ui.x>UIW-190&&ui.x<=UIW-100){muted=!muted;PlayerPrefs.SetInt("ConbiniMute",muted?1:0);if(!muted)Sound(pickSound);}
                else if(ui.y<48&&ui.x>UIW-100){if(resetClock>0)ResetGame();else resetClock=2;}
                else if(ui.y>90){anchor=pos;dragging=true;dragMovement=Vector2.zero;}
            }
            if(up||!pressed){dragging=false;dragMovement=Vector2.zero;}
            if(dragging&&pressed){
                float radius=JoystickRadius;
                var delta=pos-anchor;
                // Floating origin follows excess travel, so reversing does not require a long drag back.
                if(delta.sqrMagnitude>radius*radius){anchor=pos-delta.normalized*radius;delta=pos-anchor;}
                float magnitude=Mathf.Clamp01(delta.magnitude/radius);
                const float deadZone=.08f;
                var desired=magnitude<=deadZone?Vector2.zero:delta.normalized*((magnitude-deadZone)/(1f-deadZone));
                dragMovement=desired==Vector2.zero?Vector2.zero:Vector2.Lerp(dragMovement,desired,1f-Mathf.Exp(-Time.unscaledDeltaTime/.035f));
                keys+=dragMovement;
            }
            return Vector2.ClampMagnitude(keys,1);
        }
        private void ResetGame()
        {
            state=new StoreState();state.Save();
            foreach(var a in customers)Destroy(a.root);customers.Clear();
            workerBag[0]=workerBag[1]=0;player.position=new(5,6);worker.position=new(3.6f,4.7f);
            RebuildObstacles();ApplyStock();resetClock=0;spawnClock=0;cashClock=0;
        }
        private string Goal()
        {
            if(StoreState.Total(state.bag)>0)return "Carry goods to matching shelf";
            if(customers.Exists(a=>a.mode==Mode.Queue))return "Go to checkout to serve customers";
            return state.stock[0]<4?"Pick up milk at the warehouse":"Keep serving and upgrade your store";
        }
        private void OnGUI()
        {
            if(state==null||cam==null)return;
            var prior=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new(UIScale,UIScale,1));
            float w=UIW,h=UIH;
            var label=new GUIStyle(GUI.skin.label){fontSize=20,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter};
            label.normal.textColor=C("#254F42");
            var panel=new GUIStyle(GUI.skin.box){fontSize=18,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            panel.normal.textColor=Color.white;
            if(panelTexture==null){panelTexture=new Texture2D(1,1);panelTexture.SetPixel(0,0,C("#FFF8E9"));panelTexture.Apply();}
            GUI.DrawTexture(new Rect(10,10,w-20,76),panelTexture);
            GUI.Label(new Rect(16,10,w-216,35),"CONBINI RUSH  •  V0.2.1",label);
            GUI.Label(new Rect(14,45,w-28,33),$"¥ {state.money}    |    Carry {StoreState.Total(state.bag)}/{state.cap}    |    Sold {state.sold}",label);
            GUI.Box(new Rect(w-190,10,85,35),muted?"Sound off":"Sound on",panel);
            GUI.Box(new Rect(w-100,10,85,35),resetClock>0?"Again?":"Reset",panel);
            GUI.Label(new Rect(10,87,w-20,33),Goal(),label);
            string[] names={"Capacity "+state.cap,"Speed "+(state.speed+1),"Hire worker","Ice cream"};
            for(int i=0;i<4;i++){
                bool done=state.Complete(i);bool available=!done&&state.money>=state.Cost(i);
                var rect=new Rect(i*w/4+5,h-72,w/4-10,64);
                var tex=available?uiGreen:uiGray;
                string caption=names[i]+"\n"+(done?"Done":"¥ "+state.Cost(i));
                if(tex!=null){GUI.DrawTexture(rect,tex,ScaleMode.StretchToFill);GUI.Label(rect,caption,panel);}
                else{GUI.color=available?C("#70D0A0"):C("#A3A9A0");GUI.Box(rect,caption,panel);GUI.color=Color.white;}
            }
            GUI.color=Color.white;
            // Context labels live at ground level; no large persistent billboards across actors.
            for(int i=0;i<(state.expand?2:1);i++){
                if(Near(player,sources[i],1.7f)&&StoreState.Total(state.bag)<state.cap)WorldLabel(sources[i],i==0?"Pick milk":"Pick ice cream",label);
                if(Near(player,shelves[i],1.7f)&&state.bag[i]>0)WorldLabel(shelves[i],"Restock "+state.stock[i]+"/12",label);
            }
            if(Near(player,register,1.8f)&&customers.Exists(a=>a.mode==Mode.Queue))WorldLabel(register,"Checkout",label);
            if(cashClock>0)WorldLabel(register,cashText,label,1.5f+(1.1f-cashClock));
            if(dragging){
                var p=new Vector2(anchor.x/UIScale,(Screen.height-anchor.y)/UIScale);
                float radius=JoystickRadius/UIScale;
                var d=Vector2.ClampMagnitude((pointer-anchor)/UIScale,radius);
                DrawJoystickDisc(p,radius,new Color(.48f,.50f,.52f,.28f));
                DrawJoystickDisc(new Vector2(p.x+d.x,p.y-d.y),radius*.34f,new Color(.65f,.67f,.69f,.80f));
            }
            GUI.matrix=prior;
        }
        private void DrawJoystickDisc(Vector2 center,float radius,Color tint)
        {
            if(joystickCircle==null){
                const int n=96;
                joystickCircle=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Joystick circle",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                var pixels=new Color32[n*n];
                for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                    float d=Vector2.Distance(new Vector2(x+.5f,y+.5f),new Vector2(n*.5f,n*.5f));
                    pixels[y*n+x]=new Color32(255,255,255,(byte)Mathf.RoundToInt(255f*Mathf.Clamp01(n*.5f-d)));
                }
                joystickCircle.SetPixels32(pixels);joystickCircle.Apply(false,true);
            }
            var prior=GUI.color;GUI.color=tint;
            GUI.DrawTexture(new Rect(center.x-radius,center.y-radius,radius*2,radius*2),joystickCircle);
            GUI.color=prior;
        }
        private void OnApplicationFocus(bool focused){if(!focused){dragging=false;touchInput=false;dragMovement=Vector2.zero;}}
        private void OnDestroy(){if(joystickCircle!=null)Destroy(joystickCircle);}
        private void WorldLabel(Vector2 p,string text,GUIStyle style,float elevation=.12f)
        {
            var v=cam.WorldToScreenPoint(new Vector3(p.x,elevation,p.y));
            if(v.z>0)GUI.Label(new Rect(v.x/UIScale-95,(Screen.height-v.y)/UIScale-12,190,24),text,style);
        }
        private void OnApplicationPause(bool paused){if(paused){dragging=false;touchInput=false;dragMovement=Vector2.zero;if(state!=null)state.Save();}}
        private void OnApplicationQuit(){if(state!=null)state.Save();}
    }
}
