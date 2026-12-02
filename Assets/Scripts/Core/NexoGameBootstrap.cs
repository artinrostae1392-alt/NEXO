using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Nexo.Player;
using Nexo.CameraSystem;
using Nexo.UI;
using Nexo.Vehicles;

namespace Nexo.Core
{
    [DisallowMultipleComponent]
    public sealed class NexoGameBootstrap : MonoBehaviour
    {
        private ThirdPersonMotor motor;
        private ThirdPersonCameraRig rig;
        private NexoVehicleController car;
        private NexoVehicleController[] vehicles;
        private NexoVehicleController activeVehicle;
        private Text fuelLabel;
        private readonly Vector3 fuelStationPosition = new Vector3(18f,0f,36f);
        private Transform player;
        private Renderer playerRenderer;
        private Text moneyLabel, messageLabel, carLabel, jobLabel;
        private Image mapDot, destinationDot, hungerFill, thirstFill, restFill, healthFill;
        private int money = 500, reward;
        private const string SaveMoney = "nexo_money";
        private const string SaveHunger = "nexo_hunger";
        private const string SaveThirst = "nexo_thirst";
        private const string SaveRest = "nexo_rest";
        private const string SaveHealth = "nexo_health";
        private const string SaveHotel = "nexo_hotel_room";
        private const string SaveBread = "nexo_bread";
        private const string SaveSandwich = "nexo_sandwich";
        private const string SaveSoup = "nexo_soup";
        private const string SaveBaker = "nexo_baker";
        private const string SaveChef = "nexo_chef";
        private const string SaveX = "nexo_player_x";
        private const string SaveZ = "nexo_player_z";
        private bool driving, jobActive, hotelRoomRented, dead, gameStarted;
        private float hunger=100f, thirst=100f, rest=100f, health=100f;
        private Vector3 destination;
        private Transform beacon;
        private GameObject menuOverlay, customizePanel, economyPanel;
        private RectTransform hudRoot;
        private Text economyStatus;
        private int breadCount, sandwichCount, soupCount;
        private bool bakerJob, chefJob;
        private GameObject careersPanel;
        private Text careersStatus;
        private int selectedCareer=-1;
        private float nextCareerWorkAt;
        private readonly string[] careerNames = {"Fuel Producer","Fuel Tanker Driver","Miner","Carpenter","Fisher","Farmer","Mechanic","Taxi Driver","Construction Worker","Recycler"};
        private readonly string[] careerTasks = {
            "Process crude oil into fuel at the refinery.",
            "Deliver a fuel shipment to a city gas station.",
            "Collect mineral orders from the mine.",
            "Build furniture for local customers.",
            "Catch fish and deliver the order to a restaurant.",
            "Harvest crops and deliver fresh produce.",
            "Complete a vehicle service request.",
            "Pick up a passenger and complete the taxi route.",
            "Deliver materials to an active building site.",
            "Collect sorted waste and deliver it to the recycling center."
        };
        private readonly int[] careerCosts = {420,260,220,240,180,200,350,160,280,150};
        private readonly int[] careerRewards = {145,115,90,105,85,95,135,80,120,75};
        private readonly string[] careerKeys = {"fuel_producer","fuel_driver","miner","carpenter","fisher","farmer","mechanic","taxi","builder","recycler"};
        private bool[] careerOwned = new bool[10];
        private float messageEnd;

        private void Start()
        {
            Application.targetFrameRate = 30;
            Application.runInBackground = false;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            QualitySettings.vSyncCount = 0;
            QualitySettings.shadowDistance = 60f;
            RenderSettings.ambientLight = new Color(.58f,.63f,.7f);
            RenderSettings.fog = true;
            RenderSettings.fogColor = new Color(.67f,.75f,.82f);
            RenderSettings.fogStartDistance = 75f;
            RenderSettings.fogEndDistance = 180f;
            if(PlayerPrefs.GetInt("nexo_economy_v2",0)==0){money=500;PlayerPrefs.SetInt("nexo_economy_v2",1);PlayerPrefs.SetInt(SaveMoney,money);PlayerPrefs.Save();}
            else money = PlayerPrefs.GetInt(SaveMoney, 500);
            hunger=PlayerPrefs.GetFloat(SaveHunger,100f); thirst=PlayerPrefs.GetFloat(SaveThirst,100f);
            rest=PlayerPrefs.GetFloat(SaveRest,100f); health=PlayerPrefs.GetFloat(SaveHealth,100f);
            hotelRoomRented=PlayerPrefs.GetInt(SaveHotel,0)==1;
            breadCount=PlayerPrefs.GetInt(SaveBread,0); sandwichCount=PlayerPrefs.GetInt(SaveSandwich,0); soupCount=PlayerPrefs.GetInt(SaveSoup,0);
            bakerJob=PlayerPrefs.GetInt(SaveBaker,0)==1; chefJob=PlayerPrefs.GetInt(SaveChef,0)==1;
            for(int i=0;i<careerOwned.Length;i++) careerOwned[i]=PlayerPrefs.GetInt("nexo_career_"+careerKeys[i],0)==1;
            BuildLighting();
            BuildCity();
            BuildFuelStation();
            BuildHotel();
            BuildPlayer();
            player.position = new Vector3(PlayerPrefs.GetFloat(SaveX, 4f), 0f, PlayerPrefs.GetFloat(SaveZ, -14f));
            BuildCar();
            BuildHud();
            RefreshFuelLabel();
            RefreshNeeds();
            Message("Welcome to NEXO City. Explore the district and take a delivery job.");
        }

        private void Update()
        {
            if (!dead && gameStarted) UpdateNeeds();
            if (jobActive)
            {
                Vector3 p = driving && activeVehicle != null ? activeVehicle.transform.position : player.position;
                if (Vector3.Distance(p, destination) < 4.5f)
                {
                    jobActive = false;
                    if (beacon != null) Destroy(beacon.gameObject);
                    money += reward;
                    moneyLabel.text = "$" + money.ToString("N0");
                    SaveProgress();
                    jobLabel.text = "NEW DELIVERY";
                    Message("Delivery complete  +$" + reward.ToString("N0"));
                }
            }
            if (driving && activeVehicle != null) RefreshFuelLabel();
            if (mapDot != null)
            {
                Vector3 p = driving && activeVehicle != null ? activeVehicle.transform.position : player.position;
                mapDot.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(p.x * .55f,-105f,105f), Mathf.Clamp(p.z * .55f,-48f,48f));
                if (destinationDot != null)
                {
                    destinationDot.gameObject.SetActive(jobActive);
                    if (jobActive) destinationDot.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(destination.x * .55f,-105f,105f), Mathf.Clamp(destination.z * .55f,-48f,48f));
                }
            }
            if (messageLabel != null && Time.time > messageEnd) messageLabel.text = "";
        }

        private void BuildLighting()
        {
            GameObject sun = new GameObject("NEXO Sun");
            Light l = sun.AddComponent<Light>();
            l.type = LightType.Directional; l.intensity = 1.15f;
            l.color = new Color(1f,.91f,.79f); l.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(48f,-32f,0f);
        }

        private void BuildCity()
        {
            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "City Terrain"; ground.transform.localScale = new Vector3(18,1,18);
            ground.GetComponent<Renderer>().sharedMaterial = Mat(new Color(.25f,.4f,.28f));
            Material road = Mat(new Color(.12f,.14f,.17f));
            Material pavement = Mat(new Color(.54f,.57f,.59f));
            Cube("Main Avenue",new Vector3(0,.025f,0),new Vector3(12,.05f,180),road);
            Cube("Cross Avenue",new Vector3(0,.03f,0),new Vector3(180,.06f,12),road);
            Cube("West Footpath",new Vector3(-7,.08f,0),new Vector3(2,.16f,180),pavement);
            Cube("East Footpath",new Vector3(7,.08f,0),new Vector3(2,.16f,180),pavement);
            Cube("North Footpath",new Vector3(0,.08f,7),new Vector3(180,.16f,2),pavement);
            Cube("South Footpath",new Vector3(0,.08f,-7),new Vector3(180,.16f,2),pavement);
            Material stripe = Mat(new Color(.9f,.83f,.62f));
            for(int i=-78;i<=78;i+=13)
            {
                Cube("Road Marking",new Vector3(0,.065f,i),new Vector3(.16f,.02f,5),stripe,false);
                Cube("Road Marking",new Vector3(i,.065f,0),new Vector3(5,.02f,.16f),stripe,false);
            }
            Color[] palette = {new Color(.72f,.72f,.68f),new Color(.62f,.71f,.76f),new Color(.76f,.66f,.55f),new Color(.55f,.63f,.66f),new Color(.79f,.77f,.7f)};
            float[] slots = {-62,-39,39,62}; int n=0;
            foreach(float x in slots) foreach(float z in slots)
            {
                float h=12+(n*7%5)*3;
                BuildBuilding(new Vector3(x,0,z),h,palette[n%palette.Length],n++);
            }
            BuildPark(new Vector3(-28,0,30));
            BuildPark(new Vector3(28,0,-30));
            for(int z=-72;z<=72;z+=24){BuildLamp(new Vector3(-9,0,z));BuildLamp(new Vector3(9,0,z));}
            BuildPedestrians();
        }


        private void BuildHotel()
        {
            Vector3 p=new Vector3(0,0,78);
            Material stone=Mat(new Color(.22f,.29f,.37f));
            Material glass=Mat(new Color(.12f,.48f,.58f));
            Cube("NEXO Grand Hotel",p+new Vector3(0,10,0),new Vector3(25,20,20),stone);
            Cube("Hotel Entrance",p+new Vector3(0,2,-10.2f),new Vector3(8,4,.5f),glass,false);
            Cube("Hotel Canopy",p+new Vector3(0,4,-12),new Vector3(13,.6f,4),Mat(new Color(.72f,.55f,.28f)),false);
            Cube("Hotel Sign",p+new Vector3(0,15,-10.3f),new Vector3(12,2,.4f),Mat(new Color(.04f,.42f,.5f),true),false);
            for(int floor=0;floor<4;floor++) for(int side=-1;side<=1;side++)
                Cube("Hotel Window",p+new Vector3(side*7,6+floor*3.4f,-10.25f),new Vector3(3.2f,2.1f,.12f),glass,false);
        }

        private void BuildPedestrians()
        {
            Vector3[][] routes =
            {
                new[] { new Vector3(-9,0,-32), new Vector3(-9,0,-12), new Vector3(-9,0,-32) },
                new[] { new Vector3(9,0,18), new Vector3(9,0,42), new Vector3(9,0,18) },
                new[] { new Vector3(-24,0,18), new Vector3(-30,0,18), new Vector3(-24,0,18) },
                new[] { new Vector3(22,0,-18), new Vector3(34,0,-18), new Vector3(22,0,-18) },
                new[] { new Vector3(-28,0,30), new Vector3(-22,0,34), new Vector3(-28,0,30) },
                new[] { new Vector3(28,0,-30), new Vector3(22,0,-34), new Vector3(28,0,-30) }
            };
            Color[] clothes = { new Color(.75f,.25f,.2f), new Color(.2f,.42f,.75f), new Color(.8f,.62f,.22f), new Color(.3f,.62f,.42f), new Color(.55f,.38f,.7f), new Color(.78f,.78f,.78f) };
            for(int i=0;i<routes.Length;i++)
            {
                GameObject npc=GameObject.CreatePrimitive(PrimitiveType.Capsule);
                npc.name="City Pedestrian "+(i+1);
                npc.transform.position=routes[i][0]+Vector3.up*.05f;
                npc.transform.localScale=new Vector3(.62f,.95f,.62f);
                npc.GetComponent<Renderer>().material=Mat(clothes[i]);
                Destroy(npc.GetComponent<Collider>());
                GameObject head=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.transform.SetParent(npc.transform,false);
                head.transform.localPosition=new Vector3(0,1.05f,0);
                head.transform.localScale=new Vector3(.48f,.48f,.48f);
                head.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.72f,.55f,.42f));
                Destroy(head.GetComponent<Collider>());
                Nexo.World.NexoPedestrian walker=npc.AddComponent<Nexo.World.NexoPedestrian>();
                walker.SetRoute(routes[i],.8f+(i%3)*.18f);
            }
        }

        private void BuildBuilding(Vector3 p,float h,Color color,int id)
        {
            float w=15+(id%3)*1.5f,d=14+(id%2)*2;
            Cube("Building "+id,p+Vector3.up*h*.5f,new Vector3(w,h,d),Mat(color));
            Material glass=Mat(new Color(.16f,.32f,.42f));
            Material trim=Mat(new Color(.86f,.83f,.75f));
            Cube("Roof Edge",p+Vector3.up*(h+.2f),new Vector3(w+.4f,.4f,d+.4f),trim,false);
            int floors=Mathf.FloorToInt(h/3.1f);
            for(int f=0;f<floors;f++) for(int c=-1;c<=1;c++)
            {
                float y=1.8f+f*3.05f,x=c*4.1f;
                Cube("Facade Window",p+new Vector3(x,y,-d*.5f-.04f),new Vector3(2.5f,1.65f,.08f),glass,false);
                Cube("Facade Window",p+new Vector3(x,y,d*.5f+.04f),new Vector3(2.5f,1.65f,.08f),glass,false);
                Cube("Side Window",p+new Vector3(-w*.5f-.04f,y,x*.7f),new Vector3(.08f,1.65f,2.2f),glass,false);
                Cube("Side Window",p+new Vector3(w*.5f+.04f,y,x*.7f),new Vector3(.08f,1.65f,2.2f),glass,false);
            }
            Cube("Storefront Sign",p+new Vector3(0,3,-d*.5f-.1f),new Vector3(6,.65f,.15f),Mat(new Color(.08f,.42f,.5f)),false);
        }

        private void BuildPark(Vector3 p)
        {
            Cube("Park Lawn",p+Vector3.up*.05f,new Vector3(23,.1f,22),Mat(new Color(.3f,.48f,.3f)),false);
            Cube("Park Walkway",p+Vector3.up*.12f,new Vector3(2.2f,.12f,20),Mat(new Color(.68f,.65f,.57f)),false);
            for(int i=0;i<8;i++)
            {
                Vector3 t=p+new Vector3((i%4-1.5f)*5,0,(i/4==0?-7:7));
                GameObject trunk=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                trunk.transform.position=t+Vector3.up*1.5f; trunk.transform.localScale=new Vector3(.4f,1.5f,.4f);
                trunk.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.28f,.19f,.12f));
                GameObject crown=GameObject.CreatePrimitive(PrimitiveType.Sphere);
                crown.transform.position=t+Vector3.up*3.8f; crown.transform.localScale=new Vector3(3.2f,3.5f,3.2f);
                crown.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.16f,.36f,.2f));
                Destroy(crown.GetComponent<Collider>());
            }
        }

        private void BuildLamp(Vector3 p)
        {
            GameObject pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.position=p+Vector3.up*3; pole.transform.localScale=new Vector3(.13f,3,.13f);
            pole.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.18f,.21f,.24f));
            GameObject head=GameObject.CreatePrimitive(PrimitiveType.Sphere);
            head.transform.position=p+Vector3.up*6; head.transform.localScale=new Vector3(.6f,.25f,.6f);
            head.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.82f,.48f),true);
            Destroy(head.GetComponent<Collider>());
        }

        private void BuildPlayer()
        {
            GameObject actor=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            actor.name="Player"; actor.transform.position=new Vector3(4,0,-14);
            playerRenderer=actor.GetComponent<Renderer>();
            Color[] styles = { new Color(.12f,.48f,.85f), new Color(.78f,.28f,.18f), new Color(.18f,.58f,.39f), new Color(.48f,.35f,.72f) };
            int style = Mathf.Clamp(PlayerPrefs.GetInt("nexo_character_style", 0), 0, styles.Length - 1);
            playerRenderer.material=Mat(styles[style]);
            Destroy(actor.GetComponent<CapsuleCollider>());
            CharacterController cc=actor.AddComponent<CharacterController>();
            cc.height=1.9f; cc.radius=.36f; cc.center=new Vector3(0,.95f,0);
            motor=actor.AddComponent<ThirdPersonMotor>(); player=actor.transform;
            Camera cam=Camera.main;
            if(cam==null)
            {
                GameObject cameraObject=new GameObject("Main Camera"); cameraObject.tag="MainCamera";
                cam=cameraObject.AddComponent<Camera>(); cameraObject.AddComponent<AudioListener>();
            }
            cam.fieldOfView=62; cam.nearClipPlane=.08f;
            rig=cam.GetComponent<ThirdPersonCameraRig>();
            if(rig==null) rig=cam.gameObject.AddComponent<ThirdPersonCameraRig>();
            rig.SetTarget(player); motor.SetCameraTransform(cam.transform);
        }

        private void BuildCar()
        {
            vehicles = new NexoVehicleController[4];
            vehicles[0] = CreateVehicle("Saipa Pride 131",new Vector3(10,.65f,-14),new Color(.78f,.78f,.72f),false,42f,.12f);
            vehicles[1] = CreateVehicle("Peugeot 405",new Vector3(16,.65f,-14),new Color(.12f,.25f,.62f),false,70f,.15f);
            vehicles[2] = CreateVehicle("Samand LX",new Vector3(22,.65f,-14),new Color(.72f,.16f,.12f),false,66f,.145f);
            vehicles[3] = CreateVehicle("NEXO Fuel Tanker",new Vector3(29,.85f,-14),new Color(.9f,.62f,.12f),true,220f,.26f);
            car=vehicles[0];
        }

        private NexoVehicleController CreateVehicle(string vehicleName,Vector3 position,Color paint,bool tanker,float capacity,float consumption)
        {
            GameObject body=GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name=vehicleName; body.transform.position=position;
            body.transform.localScale=tanker?new Vector3(2.5f,1.15f,5.8f):new Vector3(2f,.72f,4.2f);
            body.GetComponent<Renderer>().material=Mat(paint);
            body.AddComponent<Rigidbody>();
            NexoVehicleController controller=body.AddComponent<NexoVehicleController>();
            controller.ConfigureFuel(capacity,PlayerPrefs.GetFloat("nexo_fuel_"+vehicleName,capacity),consumption);
            Material tire=Mat(new Color(.035f,.04f,.045f));
            float side=tanker?1.22f:1.02f;
            float axle=tanker?1.9f:1.35f;
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
            {
                GameObject wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.transform.SetParent(body.transform,false);
                wheel.transform.localPosition=new Vector3(x*side,-.32f,z*axle);
                wheel.transform.localRotation=Quaternion.Euler(0,0,90);
                wheel.transform.localScale=new Vector3(tanker?.82f:.68f,.22f,tanker?.82f:.68f);
                wheel.GetComponent<Renderer>().sharedMaterial=tire;
                Destroy(wheel.GetComponent<Collider>());
            }
            if(tanker)
            {
                GameObject tank=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                tank.name="Fuel Tank"; tank.transform.SetParent(body.transform,false);
                tank.transform.localPosition=new Vector3(0,.88f,.35f);
                tank.transform.localRotation=Quaternion.Euler(90,0,0);
                tank.transform.localScale=new Vector3(1.7f,3.8f,1.7f);
                tank.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.78f,.8f,.82f));
                Destroy(tank.GetComponent<Collider>());
                GameObject cab=GameObject.CreatePrimitive(PrimitiveType.Cube);
                cab.name="Tanker Cab"; cab.transform.SetParent(body.transform,false);
                cab.transform.localPosition=new Vector3(0,.82f,-2.05f); cab.transform.localScale=new Vector3(2.35f,1.45f,1.45f);
                cab.GetComponent<Renderer>().sharedMaterial=Mat(paint); Destroy(cab.GetComponent<Collider>());
            }
            else
            {
                GameObject cabin=GameObject.CreatePrimitive(PrimitiveType.Cube);
                cabin.transform.SetParent(body.transform,false); cabin.transform.localPosition=new Vector3(0,.62f,-.2f);
                cabin.transform.localScale=new Vector3(1.62f,.72f,1.9f);
                cabin.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.12f,.22f,.28f));
                Destroy(cabin.GetComponent<Collider>());
                GameObject hood=GameObject.CreatePrimitive(PrimitiveType.Cube);
                hood.transform.SetParent(body.transform,false); hood.transform.localPosition=new Vector3(0,.2f,1.35f);
                hood.transform.localScale=new Vector3(1.92f,.35f,1.2f);
                hood.GetComponent<Renderer>().sharedMaterial=Mat(paint); Destroy(hood.GetComponent<Collider>());
                for(int x=-1;x<=1;x+=2)
                {
                    GameObject light=GameObject.CreatePrimitive(PrimitiveType.Cube);
                    light.name="Headlight"; light.transform.SetParent(body.transform,false);
                    light.transform.localPosition=new Vector3(x*.68f,.12f,2.12f); light.transform.localScale=new Vector3(.35f,.2f,.08f);
                    light.GetComponent<Renderer>().sharedMaterial=Mat(new Color(1f,.88f,.55f),true); Destroy(light.GetComponent<Collider>());
                }
            }
            return controller;
        }

        private void BuildFuelStation()
        {
            Vector3 p=fuelStationPosition;
            Cube("NEXO Fuel Station Lot",p+new Vector3(0,.04f,0),new Vector3(24,.08f,20),Mat(new Color(.22f,.25f,.25f)),false);
            Cube("Fuel Station Canopy",p+new Vector3(0,4,0),new Vector3(18,.45f,12),Mat(new Color(.9f,.9f,.86f)),false);
            for(int x=-1;x<=1;x+=2) for(int z=-1;z<=1;z+=2)
                Cube("Canopy Support",p+new Vector3(x*8,2,z*5),new Vector3(.35f,4,.35f),Mat(new Color(.78f,.12f,.08f)),false);
            for(int i=-1;i<=1;i++)
            {
                Cube("Fuel Pump",p+new Vector3(i*5,1.1f,-1),new Vector3(1.1f,2.2f,1),Mat(new Color(.82f,.84f,.86f)));
                Cube("Fuel Pump Screen",p+new Vector3(i*5,1.45f,-1.53f),new Vector3(.65f,.42f,.08f),Mat(new Color(.04f,.12f,.15f),true),false);
            }
            Cube("Fuel Station Sign",p+new Vector3(0,6.2f,5.8f),new Vector3(8,1.3f,.3f),Mat(new Color(.72f,.08f,.06f)),false);
        }
            GameObject body=GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name="NEXO Compact"; body.transform.position=new Vector3(10,.75f,-14);
            body.transform.localScale=new Vector3(2.1f,.85f,4.1f);
            body.GetComponent<Renderer>().material=Mat(new Color(.07f,.42f,.58f));
            body.AddComponent<Rigidbody>(); car=body.AddComponent<NexoVehicleController>();
            Material tire=Mat(new Color(.05f,.06f,.07f));
            for(int side=-1;side<=1;side+=2) for(int axle=-1;axle<=1;axle+=2)
            {
                GameObject wheel=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                wheel.transform.SetParent(body.transform,false);
                wheel.transform.localPosition=new Vector3(side*1.03f,-.3f,axle*1.35f);
                wheel.transform.localRotation=Quaternion.Euler(0,0,90);
                wheel.transform.localScale=new Vector3(.68f,.22f,.68f);
                wheel.GetComponent<Renderer>().sharedMaterial=tire;
                Destroy(wheel.GetComponent<Collider>());
            }
            GameObject glass=GameObject.CreatePrimitive(PrimitiveType.Cube);
            glass.transform.SetParent(body.transform,false); glass.transform.localPosition=new Vector3(0,.68f,-.25f);
            glass.transform.localScale=new Vector3(1.7f,.65f,1.55f);
            glass.GetComponent<Renderer>().sharedMaterial=Mat(new Color(.12f,.24f,.3f));
            Destroy(glass.GetComponent<Collider>());
        }

        private void BuildHud()
        {
            if(EventSystem.current==null) new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            GameObject go=new GameObject("NEXO HUD",typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));
            Canvas canvas=go.GetComponent<Canvas>(); canvas.renderMode=RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler=go.GetComponent<CanvasScaler>(); scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1920,1080); scaler.matchWidthOrHeight=.5f;
            RectTransform root=go.GetComponent<RectTransform>();
            hudRoot=root;
            Image moneyBox=Panel(root,"Wallet",new Vector2(0,1),new Vector2(0,1),new Vector2(300,82),new Vector2(170,-65),new Color(.03f,.08f,.12f,.88f));
            moneyLabel=Label(moneyBox.rectTransform,"$"+money.ToString("N0"),30,new Color(.4f,.95f,.7f),TextAnchor.MiddleCenter,Vector2.zero,Vector2.one);

            Image needs=Panel(root,"Needs HUD",new Vector2(0,1),new Vector2(0,1),new Vector2(330,170),new Vector2(175,-275),new Color(.025f,.055f,.085f,.9f));
            Label(needs.rectTransform,"VITALS",17,new Color(.55f,.88f,.95f),TextAnchor.MiddleLeft,new Vector2(.08f,.82f),new Vector2(.08f,.82f),new Vector2(130,25));
            hungerFill=NeedBar(needs.rectTransform,"HUNGER",new Vector2(.08f,.62f),new Color(.96f,.66f,.2f));
            thirstFill=NeedBar(needs.rectTransform,"THIRST",new Vector2(.08f,.40f),new Color(.2f,.72f,1f));
            restFill=NeedBar(needs.rectTransform,"REST",new Vector2(.08f,.18f),new Color(.65f,.55f,.95f));
            healthFill=NeedBar(needs.rectTransform,"HP",new Vector2(.55f,.18f),new Color(.25f,.9f,.55f));
            Image map=Panel(root,"District Map",new Vector2(1,1),new Vector2(1,1),new Vector2(260,145),new Vector2(-155,-110),new Color(.03f,.08f,.12f,.92f));
            Panel(map.rectTransform,"Map Avenue",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(20,130),Vector2.zero,new Color(.42f,.48f,.52f));
            Panel(map.rectTransform,"Map Cross Street",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(245,16),Vector2.zero,new Color(.42f,.48f,.52f));
            Panel(map.rectTransform,"Map Park",new Vector2(.18f,.25f),new Vector2(.18f,.25f),new Vector2(45,28),new Vector2(0,0),new Color(.15f,.42f,.24f));
            Panel(map.rectTransform,"Map Park",new Vector2(.82f,.75f),new Vector2(.82f,.75f),new Vector2(45,28),new Vector2(0,0),new Color(.15f,.42f,.24f));
            mapDot=Panel(map.rectTransform,"Player Marker",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(13,13),Vector2.zero,new Color(.15f,.9f,1f));
            destinationDot=Panel(map.rectTransform,"Destination Marker",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(11,11),Vector2.zero,new Color(1f,.68f,.18f));
            destinationDot.gameObject.SetActive(false);
            messageLabel=Label(root,"",19,Color.white,TextAnchor.MiddleCenter,new Vector2(.5f,.84f),new Vector2(.5f,.84f));
            messageLabel.rectTransform.sizeDelta=new Vector2(900,65);

            Image stick=Panel(root,"Move Joystick",Vector2.zero,Vector2.zero,new Vector2(205,205),new Vector2(160,150),new Color(.05f,.12f,.18f,.58f));
            Image knob=Panel(stick.rectTransform,"Handle",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(82,82),Vector2.zero,new Color(.2f,.72f,.84f,.92f));
            knob.raycastTarget=false;
            NexoVirtualJoystick joystick=stick.gameObject.AddComponent<NexoVirtualJoystick>();
            joystick.Configure(stick.rectTransform,knob.rectTransform);
            joystick.Changed += v => { if(driving) car.SetDriveInput(v); else motor.SetMoveInput(v); };

            Image look=Panel(root,"Camera Look Zone",new Vector2(.46f,.03f),new Vector2(1,.78f),Vector2.zero,Vector2.zero,new Color(1,1,1,.012f));
            NexoTouchLookArea lookArea=look.gameObject.AddComponent<NexoTouchLookArea>();
            lookArea.LookDelta += d => rig.AddLookDelta(d);

            ButtonUi(root,"BUY MEAL $80",new Vector2(0,0),new Vector2(0,0),new Vector2(190,58),new Vector2(130,55),BuyFood,out _);
            ButtonUi(root,"BUY WATER $15",new Vector2(0,0),new Vector2(0,0),new Vector2(190,58),new Vector2(335,55),BuyWater,out _);
            ButtonUi(root,"JOBS & FOOD MARKET",new Vector2(0,0),new Vector2(0,0),new Vector2(300,58),new Vector2(520,55),OpenEconomy,out _);
            ButtonUi(root,"10 CITY CAREERS",new Vector2(0,0),new Vector2(0,0),new Vector2(260,58),new Vector2(790,55),OpenCareers,out _);
            ButtonUi(root,"REFUEL $2 / UNIT",new Vector2(1,0),new Vector2(1,0),new Vector2(270,58),new Vector2(-165,55),RefuelVehicle,out _);
            fuelLabel=Label(root,"FUEL: --",18,new Color(1f,.83f,.32f),TextAnchor.MiddleCenter,new Vector2(.5f,1),new Vector2(.5f,1),new Vector2(300,42)); fuelLabel.rectTransform.anchoredPosition=new Vector2(0,-25);
            ButtonUi(root,"RENT HOTEL $120",new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(260,58),new Vector2(0,55),RentHotel,out _);
            ButtonUi(root,"REST IN ROOM",new Vector2(.5f,0),new Vector2(.5f,0),new Vector2(220,58),new Vector2(0,120),RestInHotel,out _);
            ButtonUi(root,"DELIVERY JOB",new Vector2(0,1),new Vector2(0,1),new Vector2(300,70),new Vector2(170,-160),StartJob,out jobLabel);
            ButtonUi(root,"ENTER VEHICLE",new Vector2(1,0),new Vector2(1,0),new Vector2(260,78),new Vector2(-170,145),ToggleCar,out carLabel);
            Label(root,"DRAG RIGHT SIDE TO LOOK",13,new Color(.8f,.88f,.92f),TextAnchor.MiddleCenter,new Vector2(.74f,.04f),new Vector2(.74f,.04f),new Vector2(350,32));
            BuildMainMenu(root);
        }

        private void BuildMainMenu(RectTransform root)
        {
            Image shade = Panel(root,"Main Menu Overlay",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(.015f,.035f,.06f,.94f));
            menuOverlay = shade.gameObject;
            Label(shade.rectTransform,"NEXO",56,Color.white,TextAnchor.MiddleCenter,new Vector2(.5f,.69f),new Vector2(.5f,.69f),new Vector2(700,100));
            Label(shade.rectTransform,"CITY ROLEPLAY  •  OFFLINE PROTOTYPE",18,new Color(.4f,.82f,.9f),TextAnchor.MiddleCenter,new Vector2(.5f,.60f),new Vector2(.5f,.60f),new Vector2(700,48));
            Text playLabel;
            ButtonUi(shade.rectTransform,"ENTER CITY",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(420,78),new Vector2(0,-10),StartGame,out playLabel);
            Text customizeLabel;
            ButtonUi(shade.rectTransform,"CHARACTER STYLE",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(420,68),new Vector2(0,-108),OpenCustomize,out customizeLabel);
            Label(shade.rectTransform,"MOBILE • LANDSCAPE • SINGLE PLAYER",14,new Color(.65f,.73f,.78f),TextAnchor.MiddleCenter,new Vector2(.5f,.18f),new Vector2(.5f,.18f),new Vector2(600,36));
        }

        private void StartGame()
        {
            gameStarted=true;
            if(menuOverlay!=null) menuOverlay.SetActive(false);
            Message("Welcome to the city. Walk to the car or start a delivery.");
        }

        private void OpenCustomize()
        {
            if(customizePanel!=null) Destroy(customizePanel);
            Image panel=Panel(menuOverlay.GetComponent<RectTransform>(),"Character Style Panel",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(.02f,.045f,.07f,.98f));
            customizePanel=panel.gameObject;
            Label(panel.rectTransform,"CHOOSE YOUR STYLE",34,Color.white,TextAnchor.MiddleCenter,new Vector2(.5f,.72f),new Vector2(.5f,.72f),new Vector2(600,70));
            Color[] styles={new Color(.12f,.48f,.85f),new Color(.78f,.28f,.18f),new Color(.18f,.58f,.39f),new Color(.48f,.35f,.72f)};
            string[] names={"OCEAN","EMBER","MINT","VIOLET"};
            for(int i=0;i<styles.Length;i++)
            {
                int selected=i;
                Text option;
                ButtonUi(panel.rectTransform,names[i],new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(330,58),new Vector2(0,100-i*72),styles[i],()=>SetCharacterStyle(selected),out option);
            }
            Text back;
            ButtonUi(panel.rectTransform,"BACK",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(330,58),new Vector2(0,-235),new Color(.16f,.22f,.3f),CloseCustomize,out back);
        }

        private void SetCharacterStyle(int index)
        {
            Color[] styles={new Color(.12f,.48f,.85f),new Color(.78f,.28f,.18f),new Color(.18f,.58f,.39f),new Color(.48f,.35f,.72f)};
            index=Mathf.Clamp(index,0,styles.Length-1);
            playerRenderer.material.color=styles[index];
            PlayerPrefs.SetInt("nexo_character_style",index);
            PlayerPrefs.Save();
            Message("Character style saved.");
        }

        private void CloseCustomize()
        {
            if(customizePanel!=null) Destroy(customizePanel);
            customizePanel=null;
        }


        private Image NeedBar(RectTransform parent,string label,Vector2 anchor,Color color)
        {
            Label(parent,label,13,Color.white,TextAnchor.MiddleLeft,anchor,anchor,new Vector2(100,24));
            Image bg=Panel(parent,label+" Background",new Vector2(anchor.x+.32f,anchor.y),new Vector2(anchor.x+.32f,anchor.y),new Vector2(190,14),Vector2.zero,new Color(.18f,.22f,.27f));
            Image fill=Panel(bg.rectTransform,label+" Fill",new Vector2(0,0),new Vector2(1,1),Vector2.zero,Vector2.zero,color);
            fill.type=Image.Type.Filled; fill.fillMethod=Image.FillMethod.Horizontal; fill.fillAmount=1f;
            return fill;
        }
        private void UpdateNeeds()
        {
            hunger=Mathf.Max(0,hunger-.10f*Time.deltaTime); thirst=Mathf.Max(0,thirst-.16f*Time.deltaTime);
            rest=Mathf.Max(0,rest-.12f*Time.deltaTime);
            if(hunger<=0 || thirst<=0 || rest<=0) health=Mathf.Max(0,health-3.5f*Time.deltaTime);
            RefreshNeeds();
            if(health<=0 && !dead){dead=true;motor.enabled=false;Message("You have died. Restart the game to continue.");}
        }
        private void BuyFood(){if(money<80){Message("A system meal costs $80.");return;}money-=80;hunger=Mathf.Min(100,hunger+65);RefreshMoney();RefreshNeeds();Message("System meal purchased.");}
        private void BuyWater(){if(money<15){Message("Not enough money.");return;}money-=15;thirst=Mathf.Min(100,thirst+40);RefreshMoney();RefreshNeeds();Message("Water purchased.");}
        private void RentHotel()
        {
            if(Vector3.Distance(player.position,new Vector3(0,0,78))>20f){Message("Go to NEXO Grand Hotel to rent a room.");return;}
            if(hotelRoomRented){Message("You already rented a room.");return;}
            if(money<120){Message("You need $120 to rent a room.");return;}
            money-=120;hotelRoomRented=true;PlayerPrefs.SetInt(SaveHotel,1);RefreshMoney();Message("Room rented. You can now rest.");
        }
        private void RestInHotel()
        {
            if(!hotelRoomRented){Message("Rent a hotel room first.");return;}
            rest=100;health=Mathf.Min(100,health+25);RefreshNeeds();Message("You rested. Energy restored.");
        }
        private void RefreshMoney(){if(moneyLabel!=null)moneyLabel.text="$"+money.ToString("N0");SaveProgress();}
        private void RefreshNeeds()
        {
            if(hungerFill!=null){hungerFill.fillAmount=hunger/100f;thirstFill.fillAmount=thirst/100f;restFill.fillAmount=rest/100f;healthFill.fillAmount=health/100f;}
        }

        private void OpenEconomy()
        {
            if(economyPanel!=null){economyPanel.SetActive(true);RefreshEconomy();return;}
            Image panel=Panel(hudRoot,"Jobs And Food Market",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(.015f,.035f,.055f,.97f));
            economyPanel=panel.gameObject;
            Label(panel.rectTransform,"NEXO WORK & FOOD MARKET",34,Color.white,TextAnchor.MiddleCenter,new Vector2(.5f,.88f),new Vector2(.5f,.88f),new Vector2(900,65));
            economyStatus=Label(panel.rectTransform,"",17,new Color(.75f,.88f,.92f),TextAnchor.MiddleCenter,new Vector2(.5f,.73f),new Vector2(.5f,.73f),new Vector2(1050,90));
            ButtonUi(panel.rectTransform,"BUY BAKER JOB $180",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(-390,105),BuyBakerJob,out _);
            ButtonUi(panel.rectTransform,"BUY CHEF JOB $300",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(0,105),BuyChefJob,out _);
            ButtonUi(panel.rectTransform,"BAKE BREAD  (COST $12)",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(390,105),BakeBread,out _);
            ButtonUi(panel.rectTransform,"COOK SANDWICH  ($28)",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(-390,25),CookSandwich,out _);
            ButtonUi(panel.rectTransform,"COOK SOUP  ($35)",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(0,25),CookSoup,out _);
            ButtonUi(panel.rectTransform,"SELL BREAD TO SYSTEM  $18",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(390,25),SellBread,out _);
            ButtonUi(panel.rectTransform,"SELL SANDWICH  $42",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(-195,-55),SellSandwich,out _);
            ButtonUi(panel.rectTransform,"SELL SOUP  $55",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(195,-55),SellSoup,out _);
            ButtonUi(panel.rectTransform,"BUY SYSTEM BREAD $45",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(-390,-135),BuySystemBread,out _);
            ButtonUi(panel.rectTransform,"BUY SYSTEM SANDWICH $95",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(0,-135),BuySystemSandwich,out _);
            ButtonUi(panel.rectTransform,"BUY SYSTEM SOUP $110",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(360,60),new Vector2(390,-135),BuySystemSoup,out _);
            ButtonUi(panel.rectTransform,"CLOSE",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(260,58),new Vector2(0,-230),CloseEconomy,out _);
            RefreshEconomy();
        }
        private void RefreshEconomy()
        {
            if(economyStatus==null)return;
            economyStatus.text="Cash: $"+money.ToString("N0")+"     Jobs: "+(bakerJob?"Baker ":"")+(chefJob?"Chef":"")+
                "\nInventory — Bread: "+breadCount+" | Sandwich: "+sandwichCount+" | Soup: "+soupCount+
                "\nSystem shop retail: Bread $45 / Sandwich $95 / Soup $110. Your wholesale sale prices: $18 / $42 / $55.";
        }
        private void CloseEconomy(){if(economyPanel!=null)economyPanel.SetActive(false);}
        private void BuyBakerJob(){if(bakerJob){Message("You already own the Baker job.");return;}if(money<180){Message("Baker job costs $180.");return;}money-=180;bakerJob=true;SaveProgress();RefreshMoney();RefreshEconomy();Message("Baker job unlocked.");}
        private void BuyChefJob(){if(chefJob){Message("You already own the Chef job.");return;}if(money<300){Message("Chef job costs $300.");return;}money-=300;chefJob=true;SaveProgress();RefreshMoney();RefreshEconomy();Message("Chef job unlocked.");}
        private void BakeBread(){if(!bakerJob){Message("Buy the Baker job first.");return;}if(money<12){Message("Need $12 for ingredients.");return;}money-=12;breadCount++;SaveProgress();RefreshMoney();RefreshEconomy();Message("You baked fresh bread.");}
        private void CookSandwich(){if(!chefJob){Message("Buy the Chef job first.");return;}if(money<28){Message("Need $28 for ingredients.");return;}money-=28;sandwichCount++;SaveProgress();RefreshMoney();RefreshEconomy();Message("Sandwich prepared.");}
        private void CookSoup(){if(!chefJob){Message("Buy the Chef job first.");return;}if(money<35){Message("Need $35 for ingredients.");return;}money-=35;soupCount++;SaveProgress();RefreshMoney();RefreshEconomy();Message("Soup prepared.");}
        private void SellBread(){if(breadCount<1){Message("You have no bread to sell.");return;}breadCount--;money+=18;SaveProgress();RefreshMoney();RefreshEconomy();Message("Bread sold to the system for $18.");}
        private void SellSandwich(){if(sandwichCount<1){Message("You have no sandwich to sell.");return;}sandwichCount--;money+=42;SaveProgress();RefreshMoney();RefreshEconomy();Message("Sandwich sold to the system for $42.");}
        private void SellSoup(){if(soupCount<1){Message("You have no soup to sell.");return;}soupCount--;money+=55;SaveProgress();RefreshMoney();RefreshEconomy();Message("Soup sold to the system for $55.");}
        private void BuySystemBread(){if(money<45){Message("System bread costs $45.");return;}money-=45;hunger=Mathf.Min(100,hunger+35);SaveProgress();RefreshMoney();RefreshNeeds();RefreshEconomy();Message("System bread purchased.");}
        private void BuySystemSandwich(){if(money<95){Message("System sandwich costs $95.");return;}money-=95;hunger=Mathf.Min(100,hunger+55);SaveProgress();RefreshMoney();RefreshNeeds();RefreshEconomy();Message("System sandwich purchased.");}
        private void BuySystemSoup(){if(money<110){Message("System soup costs $110.");return;}money-=110;hunger=Mathf.Min(100,hunger+60);SaveProgress();RefreshMoney();RefreshNeeds();RefreshEconomy();Message("System soup purchased.");}


        private void OpenCareers()
        {
            if(careersPanel!=null){careersPanel.SetActive(true);RefreshCareers();return;}
            Image panel=Panel(hudRoot,"City Careers Panel",Vector2.zero,Vector2.one,Vector2.zero,Vector2.zero,new Color(.012f,.03f,.05f,.98f));
            careersPanel=panel.gameObject;
            Label(panel.rectTransform,"NEXO CITY CAREERS",34,Color.white,TextAnchor.MiddleCenter,new Vector2(.5f,.92f),new Vector2(.5f,.92f),new Vector2(900,65));
            careersStatus=Label(panel.rectTransform,"Choose a career to see its work task.",17,new Color(.78f,.9f,.94f),TextAnchor.MiddleCenter,new Vector2(.5f,.79f),new Vector2(.5f,.79f),new Vector2(1100,100));
            for(int i=0;i<careerNames.Length;i++)
            {
                int index=i;
                int col=i%2, row=i/2;
                Vector2 pos=new Vector2(col==0?-245:245,155-row*76);
                ButtonUi(panel.rectTransform,careerNames[i],new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(430,58),pos,()=>SelectCareer(index),out _);
            }
            ButtonUi(panel.rectTransform,"WORK TASK",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(330,65),new Vector2(-190,-235),WorkCareer,out _);
            ButtonUi(panel.rectTransform,"CLOSE",new Vector2(.5f,.5f),new Vector2(.5f,.5f),new Vector2(250,65),new Vector2(190,-235),CloseCareers,out _);
            RefreshCareers();
        }

        private void SelectCareer(int index)
        {
            selectedCareer=Mathf.Clamp(index,0,careerNames.Length-1);
            if(!careerOwned[selectedCareer])
            {
                if(money<careerCosts[selectedCareer]){Message(careerNames[selectedCareer]+" costs $"+careerCosts[selectedCareer]+".");RefreshCareers();return;}
                money-=careerCosts[selectedCareer];
                careerOwned[selectedCareer]=true;
                PlayerPrefs.SetInt("nexo_career_"+careerKeys[selectedCareer],1);
                RefreshMoney();
                Message(careerNames[selectedCareer]+" career unlocked.");
            }
            RefreshCareers();
        }

        private void WorkCareer()
        {
            if(selectedCareer<0){Message("Select a career first.");return;}
            if(!careerOwned[selectedCareer]){Message("Unlock this career first.");return;}
            if(Time.time<nextCareerWorkAt){Message("Your next work order is not ready yet.");return;}
            nextCareerWorkAt=Time.time+15f;
            int earned=careerRewards[selectedCareer];
            money+=earned;
            RefreshMoney();
            RefreshCareers();
            Message(careerNames[selectedCareer]+" task completed. Earned $"+earned+".");
        }

        private void RefreshCareers()
        {
            if(careersStatus==null)return;
            if(selectedCareer<0){careersStatus.text="Cash: $"+money.ToString("N0")+"\nSelect one of the 10 careers below. Each career has a permanent unlock.";return;}
            int i=selectedCareer;
            careersStatus.text=careerNames[i]+"\n"+careerTasks[i]+"\n"+(careerOwned[i]?"UNLOCKED":"Unlock cost: $"+careerCosts[i])+"  |  Task reward: $"+careerRewards[i]+"  |  Work cooldown: 15 sec";
        }

        private void CloseCareers(){if(careersPanel!=null)careersPanel.SetActive(false);}


        private void RefreshFuelLabel()
        {
            if(fuelLabel==null)return;
            if(driving && activeVehicle!=null)
                fuelLabel.text="FUEL  "+activeVehicle.Fuel.ToString("0.0")+" / "+activeVehicle.FuelCapacity.ToString("0")+" L";
            else fuelLabel.text="FUEL  Enter a vehicle";
        }

        private void RefuelVehicle()
        {
            NexoVehicleController target=activeVehicle;
            if(!driving || target==null)
            {
                target=null; float nearestDistance=12f;
                if(vehicles!=null) foreach(NexoVehicleController vehicle in vehicles)
                {
                    float distance=Vector3.Distance(player.position,vehicle.transform.position);
                    if(distance<nearestDistance){nearestDistance=distance;target=vehicle;}
                }
            }
            if(target==null){Message("Stand near a vehicle at the fuel station.");return;}
            if(Vector3.Distance(target.transform.position,fuelStationPosition)>16f)
            {Message("Bring the vehicle to the NEXO fuel station first.");return;}
            float missing=target.FuelCapacity-target.Fuel;
            if(missing<.5f){Message("The tank is already full.");return;}
            int cost=Mathf.CeilToInt(missing*2f);
            if(money<cost){Message("You need $"+cost+" to fill this tank.");return;}
            money-=cost;
            target.AddFuel(missing);
            RefreshMoney();RefreshFuelLabel();
            Message(target.name+" refueled: "+missing.ToString("0")+" L. Paid $"+cost+".");
        }

        private void StartJob()
        {
            if(jobActive){Message("Complete your current delivery first.");return;}
            Vector3 from=driving?car.transform.position:player.position;
            destination=new Vector3(-48,0,48);
            reward=Mathf.Clamp(140+Mathf.RoundToInt(Vector3.Distance(from,destination)*2.1f),140,850);
            jobActive=true; beacon=CreateBeacon(destination); jobLabel.text="DELIVERY ACTIVE";
            Message("Job accepted. Reward $"+reward.ToString("N0")+" — reach the blue beacon.");
        }

        private Transform CreateBeacon(Vector3 p)
        {
            GameObject root=new GameObject("Delivery Beacon"); root.transform.position=p;
            GameObject ring=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.transform.SetParent(root.transform,false); ring.transform.localPosition=new Vector3(0,.12f,0);
            ring.transform.localScale=new Vector3(4.5f,.12f,4.5f);
            ring.GetComponent<Renderer>().material=Mat(new Color(.08f,.72f,1f),true); Destroy(ring.GetComponent<Collider>());
            GameObject pole=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.transform.SetParent(root.transform,false); pole.transform.localPosition=new Vector3(0,5,0);
            pole.transform.localScale=new Vector3(.2f,5,.2f);
            pole.GetComponent<Renderer>().material=Mat(new Color(.08f,.72f,1f),true); Destroy(pole.GetComponent<Collider>());
            return root.transform;
        }

        private void ToggleCar()
        {
            if(!driving)
            {
                NexoVehicleController nearest=null; float nearestDistance=5.5f;
                if(vehicles!=null) foreach(NexoVehicleController vehicle in vehicles)
                {
                    float distance=Vector3.Distance(player.position,vehicle.transform.position);
                    if(distance<nearestDistance){nearestDistance=distance;nearest=vehicle;}
                }
                if(nearest==null){Message("Walk closer to a vehicle first.");return;}
                if(!nearest.HasFuel){Message("This vehicle is out of fuel. Take it to a fuel station.");return;}
                activeVehicle=nearest; car=nearest; driving=true; motor.SetMoveInput(Vector2.zero); motor.enabled=false; playerRenderer.enabled=false;
                activeVehicle.SetOccupied(true); rig.SetTarget(activeVehicle.transform); carLabel.text="EXIT VEHICLE";
                RefreshFuelLabel(); Message("Driving: "+activeVehicle.name+". Fuel "+activeVehicle.Fuel.ToString("0")+" / "+activeVehicle.FuelCapacity.ToString("0"));
            }
            else
            {
                driving=false; activeVehicle.SetDriveInput(Vector2.zero); activeVehicle.SetOccupied(false);
                player.position=activeVehicle.transform.position+activeVehicle.transform.right*2.2f+Vector3.up*.1f;
                playerRenderer.enabled=true; motor.enabled=true; rig.SetTarget(player);
                activeVehicle=null; carLabel.text="ENTER VEHICLE"; RefreshFuelLabel(); Message("You left the vehicle.");
            }
        }

        private void Message(string value){messageLabel.text=value;messageEnd=Time.time+4.5f;}

        private void SaveProgress()
        {
            PlayerPrefs.SetInt(SaveMoney, money);
            PlayerPrefs.SetFloat(SaveHunger,hunger);PlayerPrefs.SetFloat(SaveThirst,thirst);
            PlayerPrefs.SetFloat(SaveRest,rest);PlayerPrefs.SetFloat(SaveHealth,health);
            PlayerPrefs.SetInt(SaveHotel,hotelRoomRented?1:0);
            PlayerPrefs.SetInt(SaveBread,breadCount);PlayerPrefs.SetInt(SaveSandwich,sandwichCount);PlayerPrefs.SetInt(SaveSoup,soupCount);
            PlayerPrefs.SetInt(SaveBaker,bakerJob?1:0);PlayerPrefs.SetInt(SaveChef,chefJob?1:0);
            for(int i=0;i<careerOwned.Length;i++) PlayerPrefs.SetInt("nexo_career_"+careerKeys[i],careerOwned[i]?1:0);
            Vector3 position = driving && activeVehicle != null ? activeVehicle.transform.position : player.position;
            if(vehicles!=null) foreach(NexoVehicleController vehicle in vehicles) if(vehicle!=null) PlayerPrefs.SetFloat("nexo_fuel_"+vehicle.name,vehicle.Fuel);
            PlayerPrefs.SetFloat(SaveX, position.x);
            PlayerPrefs.SetFloat(SaveZ, position.z);
            PlayerPrefs.Save();
        }

        private void OnApplicationPause(bool paused) { if (paused) SaveProgress(); }
        private void OnApplicationQuit() { SaveProgress(); }

        private void ButtonUi(RectTransform parent,string title,Vector2 amin,Vector2 amax,Vector2 size,Vector2 pos,UnityEngine.Events.UnityAction action,out Text label)
        {
            ButtonUi(parent,title,amin,amax,size,pos,new Color(.07f,.38f,.5f,.95f),action,out label);
        }

        private void ButtonUi(RectTransform parent,string title,Vector2 amin,Vector2 amax,Vector2 size,Vector2 pos,Color color,UnityEngine.Events.UnityAction action,out Text label)
        {
            Image image=Panel(parent,title,amin,amax,size,pos,color);
            Button button=image.gameObject.AddComponent<Button>(); button.targetGraphic=image; button.onClick.AddListener(action);
            label=Label(image.rectTransform,title,19,Color.white,TextAnchor.MiddleCenter,Vector2.zero,Vector2.one);
        }

        private Image Panel(RectTransform parent,string name,Vector2 amin,Vector2 amax,Vector2 size,Vector2 pos,Color color)
        {
            GameObject obj=new GameObject(name,typeof(RectTransform),typeof(Image)); obj.transform.SetParent(parent,false);
            RectTransform r=obj.GetComponent<RectTransform>(); r.anchorMin=amin;r.anchorMax=amax;r.sizeDelta=size;r.anchoredPosition=pos;
            Image image=obj.GetComponent<Image>();image.color=color;return image;
        }

        private Text Label(RectTransform parent,string value,int size,Color color,TextAnchor align,Vector2 amin,Vector2 amax)
        {
            return Label(parent,value,size,color,align,amin,amax,Vector2.zero);
        }

        private Text Label(RectTransform parent,string value,int size,Color color,TextAnchor align,Vector2 amin,Vector2 amax,Vector2 dimensions)
        {
            GameObject obj=new GameObject("Text",typeof(RectTransform),typeof(Text));obj.transform.SetParent(parent,false);
            RectTransform r=obj.GetComponent<RectTransform>();r.anchorMin=amin;r.anchorMax=amax;r.sizeDelta=dimensions;r.offsetMin=Vector2.zero;r.offsetMax=Vector2.zero;
            Text t=obj.GetComponent<Text>();t.text=value;t.font=Resources.GetBuiltinResource<Font>("Arial.ttf");
            t.fontSize=size;t.color=color;t.alignment=align;t.horizontalOverflow=HorizontalWrapMode.Wrap;t.verticalOverflow=VerticalWrapMode.Overflow;t.raycastTarget=false;
            return t;
        }

        private GameObject Cube(string name,Vector3 p,Vector3 scale,Material material,bool collider=true)
        {
            GameObject o=GameObject.CreatePrimitive(PrimitiveType.Cube);o.name=name;o.transform.position=p;o.transform.localScale=scale;
            Renderer renderer=o.GetComponent<Renderer>();renderer.sharedMaterial=material;
            if(!collider){Destroy(o.GetComponent<Collider>());renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;renderer.receiveShadows=false;}
            return o;
        }

        private Material Mat(Color color,bool emission=false)
        {
            Shader shader=Shader.Find("Universal Render Pipeline/Lit");if(shader==null)shader=Shader.Find("Standard");
            Material m=new Material(shader);m.color=color;
            if(emission&&m.HasProperty("_EmissionColor")){m.EnableKeyword("_EMISSION");m.SetColor("_EmissionColor",color*1.2f);}
            return m;
        }
    }
}