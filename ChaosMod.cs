using HarmonyLib;
using Newtonsoft.Json.Serialization;
using OWML.Common;
using OWML.ModHelper;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Steamworks;

namespace ChaosMod
{
    public class ChaosMod : ModBehaviour
    {
        private IQSBAPI qsb;
        public UIBar theBarButGlobalHaha;
        public static ChaosMod Instance;
        private float effectInterval = 30f;
        public float secrettimer = 30f;
        private bool fastForwarding;
        private bool lowGravity;
        private bool dvdActive;
        private bool isRemoveSpacesuitAllowed = true;
        private readonly System.Random casino = new System.Random();
        private Events lastEvent = (Events)(-1);
        private bool isFakeCrashAllowed = true;
        private bool isBlowupyes = true;
        public bool isQSBallowed = false;
        private bool showQsbWarning;
        public bool debug = false;

        public int silentExplodeCounter = 0;
        public int reverseOrbitsCounter = 0;
        public int reverseSandCounter = 0;

        private Events? forcedEvent;
        private int debugIndex;

        public void Awake()
        {
            Instance = this;
            // You won't be able to access OWML's mod helper in Awake.
            // So you probably don't want to do anything here.
            // Use Start() instead.
        }
        public override void Configure(IModConfig config)
        {
            effectInterval = config.GetSettingsValue<float>("Effect Interval");
            secrettimer = effectInterval;
            isFakeCrashAllowed = config.GetSettingsValue<bool>("Fake Crash");
            isBlowupyes = config.GetSettingsValue<bool>("Blow Up Ship");
            isRemoveSpacesuitAllowed = config.GetSettingsValue<bool>("Remove Spacesuit");
            isQSBallowed = config.GetSettingsValue<bool>("Allow QSB");
            debug = config.GetSettingsValue<bool>("Debug");
        }

        public void Update()
        {
            if (LoadManager.GetCurrentScene() != OWScene.SolarSystem && LoadManager.GetCurrentScene() != OWScene.EyeOfTheUniverse) { return; }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && debug == true)
            {
                if (keyboard[Key.Home].wasPressedThisFrame)
                {
                    debugIndex = (debugIndex + 1) % Enum.GetValues(typeof(Events)).Length;
                    UI.Notify("Debug: next event is " + (Events)debugIndex);
                }

                if (keyboard[Key.F10].wasPressedThisFrame)
                {
                    forcedEvent = (Events)debugIndex;
                    DecideWhichEvent();
                }
            }

            secrettimer -= Time.unscaledDeltaTime;

            if (secrettimer <= 0f)
            {
                DecideWhichEvent();
                secrettimer = effectInterval;
            }

            if (theBarButGlobalHaha != null)
            {
                theBarButGlobalHaha.Value = secrettimer / effectInterval;
            }
        }

        public void ItsComing(string eventName)
        {
            UI.Remove("currentEvent");
            UILabel currentEvent = UI.Label("currentEvent", "Current Event: " + eventName, Anchor.MiddleLeft);
            ModHelper.Console.WriteLine("Event: " + eventName);
        }

        public void DecideWhichEvent()
        {
            int eventsTotal = System.Enum.GetValues(typeof(Events)).Length; // the c# compiler will never fail to get me shocked WHY DO I NEED TYPEOF

            Events eventDecided;

            if (forcedEvent.HasValue)
            {
                eventDecided = forcedEvent.Value;
                forcedEvent = null;
            }
            else
            {
                eventDecided = (Events)casino.Next(0, eventsTotal);
                while (eventsTotal > 1 && eventDecided == lastEvent)
                {
                    eventDecided = (Events)casino.Next(0, eventsTotal);
                }
            }
            lastEvent = eventDecided;

            switch (eventDecided)
            {
                case Events.LowGravity:
                    ItsComing("Low Gravity (20s)");
                    if (!lowGravity)
                    {
                        StartCoroutine(LowGravity(0.25f, 20f));
                    }
                    break;

                case Events.FastForwardThirtySec:
                    ItsComing("Fast Forward 30 Seconds");
                    if (!fastForwarding)
                    {
                        StartCoroutine(FastForward(30f, 10f));
                    }
                    break;

                case Events.FakeCrash:
                    // dont announce so it funi
                    if (!isFakeCrashAllowed) { /* reroll */ DecideWhichEvent(); break; }
                    StartCoroutine(FakeCrash());
                    break;

                case Events.BigGuy:
                    StartCoroutine(BigGuy());
                    break;

                case Events.TinyGuy:
                    StartCoroutine(TinyGuy());
                    break;

                case Events.RemoveSpacesuit:
                    if (Locator.GetEyeStateManager().IsInsideTheEye()) { DecideWhichEvent(); break; } // Before the observatory is ok, since they will die a horrible death and come back to the vessel, but after the observatory you can't die and you can't complete the game without spacesuit
                    ItsComing("Remove Spacesuit");

                    if (Locator.GetPlayerSuit() == null) return;
                    var suit = Locator.GetPlayerSuit();
                    if (suit.IsWearingSuit()) suit.RemoveSuit(true);
                    break;

                case Events.BlowUpShip:
                    BlowUpShip();
                    break;

                case Events.FlipScreen:
                    StartCoroutine(FlipScreen());
                    break;

                case Events.DeduceHealthBy50:
                    ItsComing("50 Damage");
                    var body = Locator.GetPlayerBody();
                    if (body == null) break; // your lucky this time

                    var resources = body.GetComponent<PlayerResources>();

                    resources.ApplyInstantDamage(Locator.GetPlayerSuit().IsWearingSuit() ? 50 : 25, InstantDamageType.Electrical); break; // emotional damage
                case Events.NoSunExplosionMusic:
                    silentExplodeCounter++;
                    DecideWhichEvent();
                    break;

                case Events.BreakARandomShipPart:
                    BreakRandomShipPart(); break;

                case Events.CrashTheMoon: CrashMoon(); break;

                case Events.DvdScreensaver:
                    ItsComing("DVD Screensaver (15s)");
                    if (!dvdActive)
                    {
                        StartCoroutine(DvdScreensaver(15f));
                    }
                    break;

                case Events.PlayEndTimes: PlayEndTimes(); break;

                case Events.PlayAnglerFishSFX:
                    Locator.GetPlayerAudioController().PlayOneShotInternal(AudioType.DBAnglerfishBite);
                    break;

                case Events.PlayAnglerFishSFX2:
                    Locator.GetPlayerAudioController().PlayOneShotInternal(AudioType.DBAnglerfishDetectDisturbance);
                    break;

                case Events.Jumpscare:
                    UI.Video("jumpscare", "assets/jumpscare1.mp4");
                    break;
                case Events.FoxyJumpscare:
                    UI.Animation("foxy", "assets/foxy", 400f, 300f, Anchor.Center, 0f, 0f, 20f, false);
                    break;

                case Events.AccelerateInDarkBramble:
                    ItsComing("Acceleration for 0.2s");
                    bool insideBramble = PlayerState.InBrambleDimension();
                    if (!insideBramble) { DecideWhichEvent(); break; } // aw
                    StartCoroutine(Accelerate(2f));
                    break;

                case Events.ReverseOrbits:
                    reverseOrbitsCounter++;
                    if (reverseOrbitsCounter == 3)
                    {
                        ItsComing("Reverse orbits");
                        ReverseOrbits();
                        break;
                    } else
                    {
                        DecideWhichEvent(); // im so dumb i could have just did a != instead of all of this
                        break;
                    }

                case Events.Blink:
                    ItsComing("Blink");
                    StartCoroutine(Blink());
                    break;

                case Events.DecreaseLoopByFiveMinutes:
                    if (LoadManager.GetCurrentScene() == OWScene.EyeOfTheUniverse) { DecideWhichEvent(); break; }
                    ItsComing("Decrease loop by 5m");
                    TimeLoop.SetSecondsRemaining(TimeLoop.GetSecondsRemaining() - 300f);
                    break;

                case Events.ReverseSand:
                    reverseSandCounter++;
                    if (reverseSandCounter != 2) { DecideWhichEvent(); break; }
                    ReverseSandFlow();
                    break;

                case Events.ProxyPlanets:
                    if (LoadManager.GetCurrentScene() == OWScene.EyeOfTheUniverse) { DecideWhichEvent(); break; } // will break the eye, i think, better safe than sorry
                    ItsComing("Proxy Planets (15s)");
                    StartCoroutine(ProxyPlanets(15f));
                    break;

                case Events.Turn180:
                    ItsComing("Turn 180°");
                    Turn180();
                    break;

                case Events.TwoTimesHealth:
                    ItsComing("2x Max Health");
                    PlayerResources resourcesaaaaaaaaaaa = Locator.GetPlayerBody().GetComponent<PlayerResources>(); // without the aaaaaaaaaaa it says alr defined so too bad
                    Traverse.Create(resourcesaaaaaaaaaaa).Field("_currentHealth").SetValue(200f);
                    break;

                case Events.DeadBatteries: // good luck at the eye of the universe
                    ItsComing("Dead Batteries (30s)");
                    StartCoroutine(DeadBatteries(30f));
                    break;

                case Events.ControlsStuck:
                    ShipCockpitController cockpit = Locator.GetShipBody()?.GetComponentInChildren<ShipCockpitController>();
                    if (cockpit == null || !cockpit.IsPlayerAtFlightConsole()) { DecideWhichEvent(); break; } // aw
                    ItsComing("Controls Jammed (6s)");
                    cockpit.LockUpControls(6f);
                    break;

                case Events.CameraDoABarrelRoll:
                    ItsComing("Camera, do a barrel roll!");
                    StartCoroutine(CameraDoABarrelRoll(1.2f));
                    break;

                case Events.AntiTiktok:
                    ItsComing("Anti Tiktok (15s)");
                    StartCoroutine(AntiTiktok(15f));
                    break;

                case Events.ThirdPerson:
                    ItsComing("Third Person (20s)");
                    StartCoroutine(ThirdPerson(20f, 3f));
                    break;

                case Events.ScoutCamera:
                    ItsComing("Scout Camera (30s)");
                    StartCoroutine(ScoutCameraEvent(30f));
                    break;

                case Events.NomaiGibberish:
                    ItsComing("Nomai Gibberish (30s)");
                    StartCoroutine(NomaiGibberish(30f));
                    break;

                case Events.ScrambledHUDs:
                    ItsComing("Scrambled HUDs (15s)");
                    StartCoroutine(ScrambledHUDs(15f, 150f));
                    break;

                case Events.NoBrakes:
                    ItsComing("No Brakes (15s)");
                    StartCoroutine(NoBrakes(15f));
                    break;

                case Events.Screenshot:
                    if (!SteamManager.Initialized) { /* who even plays on epic */ DecideWhichEvent(); return; }
                    if (Environment.GetEnvironmentVariable("SteamAppId") == "480") { UI.Notify("An event failed to load because you are using QSB, if you want to enjoy the mod fully, disable QSB"); DecideWhichEvent(); return; } // screw you qsb
                    ItsComing("Screenshot");
                    SteamScreenshots.TriggerScreenshot();
                    break;

                case Events.SecondPersonCamera:
                    ItsComing("2nd Person Camera (15s)");
                    StartCoroutine(SecondPersonCamera(15f));
                    break;

                case Events.Noclip:
                    ItsComing("Noclip (7s)");
                    StartCoroutine(NoclipEvent(7f));
                    break;

                case Events.RandomDialogue:
                    ItsComing("Random Dialogue");
                    if (PlayerState.InConversation()) return;
                    CharacterDialogueTree[] talkers = FindObjectsOfType<CharacterDialogueTree>();
                    if (talkers.Length == 0) return;
                    talkers[UnityEngine.Random.Range(0, talkers.Length)].StartConversation();
                    break;

                case Events.TeleportToSeat:
                    ItsComing("Teleport To Seat");
                    StartCoroutine(TeleportToSeat());
                    break;
            }
        }

        private IEnumerator FastForward(float gameSeconds, float speed)
        {
            fastForwarding = true;
            float elapsed = 0f;

            while (elapsed < gameSeconds && LoadManager.GetCurrentScene() == OWScene.SolarSystem)
            {
                if (!OWTime.IsPaused())
                {
                    OWTime.SetTimeScale(speed);
                    elapsed += Time.deltaTime;
                }
                yield return null;
            }

            OWTime.SetTimeScale(1f);
            fastForwarding = false;
            UI.Remove("currentEvent");
        }

        private IEnumerator FakeCrash()
        {
            int width = Screen.width;
            int height = Screen.height;
            FullScreenMode mode = Screen.fullScreenMode;

            if (mode == FullScreenMode.ExclusiveFullScreen)
            {
                Screen.SetResolution(1280, 720, FullScreenMode.Windowed);
                yield return null;
                yield return null;
            }

            bool cursorWasVisible = Cursor.visible;
            CursorLockMode cursorLock = Cursor.lockState;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            yield return null;
            yield return null;
            WindowMover.ReleaseCursor();

            int homeX;
            int homeY;
            bool hidden = WindowMover.TryGetPosition(out homeX, out homeY) && WindowMover.TryMove(20000, 20000);

            bool shown = WindowsMessageBox.ShowError("Outer Wilds has unfortunately crashed");
            WindowsMessageBox.ShowError("Just kidding");
            ModHelper.Console.WriteLine($"Event: Fake Crash (window hidden: {hidden}, message box shown: {shown})");

            if (hidden)
            {
                WindowMover.TryMove(homeX, homeY);
            }

            Cursor.visible = cursorWasVisible;
            Cursor.lockState = cursorLock;

            if (mode == FullScreenMode.ExclusiveFullScreen)
            {
                Screen.SetResolution(width, height, mode);
            }
        }

        private IEnumerator DvdScreensaver(float seconds)
        {
            dvdActive = true;
            int width = Screen.width;
            int height = Screen.height;
            FullScreenMode mode = Screen.fullScreenMode;

            Screen.SetResolution(640, 360, FullScreenMode.Windowed);

            float screenWidth = Display.main.systemWidth;
            float screenHeight = Display.main.systemHeight;

            int homeX = 0;
            int homeY = 0;
            int windowWidth = 0;
            int windowHeight = 0;
            bool resized = false;
            float waited = 0f;

            while (waited < 3f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;

                if (WindowMover.TryGetRect(out homeX, out homeY, out windowWidth, out windowHeight) && windowWidth < screenWidth * 0.9f)
                {
                    resized = true;
                    break;
                }
            }

            if (!resized)
            {
                ModHelper.Console.WriteLine($"DVD: window never shrank ({windowWidth}x{windowHeight}, screen {screenWidth}x{screenHeight})");
                Screen.SetResolution(width, height, mode);
                dvdActive = false;
                yield break;
            }

            yield return new WaitForSecondsRealtime(0.3f);
            WindowMover.TryGetRect(out homeX, out homeY, out windowWidth, out windowHeight);
            float x = homeX;
            float y = homeY;
            float speedX = 320f;
            float speedY = 240f;
            float elapsed = 0f;

            while (elapsed < seconds)
            {
                float step = Time.unscaledDeltaTime;
                elapsed += step;
                int currentX;
                int currentY;
                WindowMover.TryGetRect(out currentX, out currentY, out windowWidth, out windowHeight);
                x += speedX * step;
                y += speedY * step;

                bool hitX = false;
                bool hitY = false;

                if (x <= 0f || x + windowWidth >= screenWidth)
                {
                    x = Mathf.Clamp(x, 0f, Mathf.Max(0f, screenWidth - windowWidth));
                    speedX = -speedX;
                    hitX = true;
                }

                if (y <= 0f || y + windowHeight >= screenHeight)
                {
                    y = Mathf.Clamp(y, 0f, Mathf.Max(0f, screenHeight - windowHeight));
                    speedY = -speedY;
                    hitY = true;
                }

                if (hitX && hitY)
                {
                    UI.Notify("CORNER!", Color.yellow, 2f); // one in one million
                }

                WindowMover.TryMove(Mathf.RoundToInt(x), Mathf.RoundToInt(y));
                yield return null;
            }

            WindowMover.TryMove(homeX, homeY);
            Screen.SetResolution(width, height, mode);
            dvdActive = false;
            UI.Remove("currentEvent");
        }

        private IEnumerator LowGravity(float multiplier, float seconds)
        {
            lowGravity = true;
            GravityVolume[] volumes = FindObjectsOfType<GravityVolume>();
            ScaleGravity(volumes, multiplier);

            float elapsed = 0f;
            while (elapsed < seconds && LoadManager.GetCurrentScene() == OWScene.SolarSystem)
            {
                elapsed += Time.deltaTime;
                yield return null;
            }

            ScaleGravity(volumes, 1f / multiplier);
            lowGravity = false;
            UI.Remove("currentEvent");
        }
        private IEnumerator Accelerate(float howmuch)
        {
            OWRigidbody ship = Locator.GetShipBody();
            if (ship == null) yield break;

            ThrusterModel model = ship.GetComponentInChildren<ThrusterModel>();
            float elapsed = 0f;

            while (elapsed < howmuch && ship != null)
            {
                model.AddTranslationalInput(Vector3.forward);
                elapsed += Time.fixedDeltaTime;
                yield return new WaitForFixedUpdate();
            }
        }

        private void ScaleGravity(GravityVolume[] volumes, float multiplier)
        {
            foreach (GravityVolume volume in volumes)
            {
                if (volume == null) continue;

                Traverse body = Traverse.Create(volume);
                body.Field("_gravitationalMass").SetValue(body.Field("_gravitationalMass").GetValue<float>() * multiplier);
                body.Field("_surfaceAcceleration").SetValue(body.Field("_surfaceAcceleration").GetValue<float>() * multiplier);
            }
        }

        IEnumerator BigGuy()
        {
            ItsComing("Big Guy (20s)");
            OWRigidbody body = Locator.GetPlayerBody();
            body.SetLocalScale(body.GetLocalScale() * 2f);
            yield return new WaitForSeconds(20);
            body.SetLocalScale(body.GetLocalScale() * 0.5f); // this will break if the player dies inbetween but well uh... chaos mod is the name of the mod so its ok
        }
        IEnumerator TinyGuy()
        {
            ItsComing("Tiny Guy (20s)");
            OWRigidbody body = Locator.GetPlayerBody();
            body.SetLocalScale(body.GetLocalScale() * 0.5f);
            yield return new WaitForSeconds(20);
            body.SetLocalScale(body.GetLocalScale() * 2f); // this will break if the player dies inbetween but well uh... chaos mod is the name of the mod so its ok
        }
        public void BlowUpShip()
        { 
            if (!isBlowupyes) { DecideWhichEvent(); return; }
            ItsComing("Blow Up Ship");

            var shipBody = Locator.GetShipBody();
            if (shipBody == null) return;

            var damage = shipBody.GetComponent<ShipDamageController>();
            if (damage == null || damage.IsDestroyed()) return;

            damage.Explode();
        }
        IEnumerator FlipScreen()
        {
            ItsComing("Flip Screen (7 seconds)");
            Camera cam = Locator.GetPlayerCamera().mainCamera;
            cam.projectionMatrix = cam.projectionMatrix * Matrix4x4.Scale(new Vector3(1f, -1f, 1f));
            yield return new WaitForSeconds(7);
            cam.ResetProjectionMatrix();
        }
        public void BreakRandomShipPart()
        {
            OWRigidbody ship = Locator.GetShipBody();
            if (ship == null) return;

            List<ShipComponent> working = ship.GetComponentsInChildren<ShipComponent>().Where(part => !part.isDamaged).ToList();
            if (working.Count == 0) return; // crazy

            ShipComponent chosen = working[casino.Next(working.Count)];
            chosen.SetDamaged(true);
            ItsComing("Broke ship part: " + chosen.componentName);
        }
        public void CrashMoon()
        {
            ItsComing("Moon is going into timber hearth");
            OWRigidbody moon = Locator.GetAstroObject(AstroObject.Name.TimberMoon).GetOWRigidbody();
            OWRigidbody planet = Locator.GetAstroObject(AstroObject.Name.TimberHearth).GetOWRigidbody();

            Vector3 toward = (planet.GetPosition() - moon.GetPosition()).normalized;
            moon.SetVelocity(planet.GetVelocity() + toward * 40f);
        }
        public void PlayEndTimes()
        {
            GlobalMusicController music = Locator.GetGlobalMusicController();
            if (music == null) return;

            Traverse body = Traverse.Create(music);
            OWAudioSource source = body.Field("_endTimesSource").GetValue<OWAudioSource>();

            Locator.GetAudioMixer().MixEndTimes(5f);
            source.time = 0f;
            source.FadeInToLibraryVolume(2f);
            body.Field("_playingEndTimes").SetValue(true);
        }
        public void ReverseOrbits()
        {
            OWRigidbody sun = Locator.GetAstroObject(AstroObject.Name.Sun).GetOWRigidbody();
            List<AstroObject> planets = FindObjectsOfType<AstroObject>().Where(body => body.GetAstroObjectType() == AstroObject.Type.Planet && body.GetOWRigidbody() != null).ToList();
            List<AstroObject> moons = FindObjectsOfType<AstroObject>().Where(body => body.GetAstroObjectType() == AstroObject.Type.Moon && body.GetOWRigidbody() != null).ToList();

            Dictionary<OWRigidbody, Vector3> change = new Dictionary<OWRigidbody, Vector3>();

            foreach (AstroObject planet in planets)
            {
                OWRigidbody body = planet.GetOWRigidbody();
                Vector3 relative = body.GetVelocity() - sun.GetVelocity();
                Vector3 reversed = sun.GetVelocity() - relative;
                change[body] = reversed - body.GetVelocity();
                body.SetVelocity(reversed);
                body.SetAngularVelocity(-body.GetAngularVelocity());
            }

            foreach (AstroObject moon in moons)
            {
                OWRigidbody body = moon.GetOWRigidbody();
                OWRigidbody parent = body.GetOrigParentBody();
                Vector3 shift = parent != null && change.ContainsKey(parent) ? change[parent] : Vector3.zero;
                body.SetVelocity(body.GetVelocity() + shift);
            }

            foreach (OWRigidbody rider in new OWRigidbody[] { Locator.GetPlayerBody(), Locator.GetShipBody() })
            {
                if (rider == null) continue;

                OWRigidbody nearest = change.Keys.OrderBy(body => (body.GetPosition() - rider.GetPosition()).sqrMagnitude).First();
                rider.SetVelocity(rider.GetVelocity() + change[nearest]);
            }
        }
        private IEnumerator Blink()
        {
            PlayerCameraEffectController eyes = Locator.GetPlayerCamera().GetComponent<PlayerCameraEffectController>();
            if (eyes == null) yield break;

            eyes.CloseEyes(0.15f);
            yield return new WaitForSeconds(0.25f);
            eyes.OpenEyes(0.3f, true);
        }
        public void ReverseSandFlow()
        {
            ItsComing("Reversed Sand");
            ReverseSandPatch.Reversed = true;
        }
        private IEnumerator ProxyPlanets(float seconds) // oh god this is messy
        {
            ProxyBody[] proxies = FindObjectsOfType<ProxyBody>().Where(proxy => proxy.realObjectTransform != null).ToArray();
            Dictionary<ProxyBody, List<Renderer>> hidden = new Dictionary<ProxyBody, List<Renderer>>();

            foreach (ProxyBody proxy in proxies)
            {
                List<Renderer> renderers = proxy.realObjectTransform.GetComponentsInChildren<Renderer>().Where(renderer => renderer.enabled).ToList();
                foreach (Renderer renderer in renderers) renderer.enabled = false;
                hidden[proxy] = renderers;

                proxy.enabled = false;
                proxy.ToggleRendering(true);
            }

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                foreach (ProxyBody proxy in proxies)
                {
                    if (proxy == null || proxy.realObjectTransform == null) continue;

                    proxy.transform.position = proxy.realObjectTransform.position;
                    proxy.transform.rotation = proxy.realObjectTransform.rotation;
                    proxy.transform.localScale = Vector3.one;
                }

                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            foreach (ProxyBody proxy in proxies)
            {
                if (proxy == null) continue;

                proxy.ToggleRendering(false);
                proxy.enabled = true;
                foreach (Renderer renderer in hidden[proxy])
                {
                    if (renderer != null) renderer.enabled = true;
                }

                UI.Remove("currentEvent");
            }
        }
        private IEnumerator DeadBatteries(float seconds)
        {
            DeadBatteriesPatch.Disabled = true;
            Flashlight flashlight = Locator.GetFlashlight();
            if (flashlight != null) flashlight.TurnOff();

            yield return new WaitForSeconds(seconds);

            DeadBatteriesPatch.Disabled = false;
            UI.Remove("currentEvent");
        }
        private IEnumerator CameraDoABarrelRoll(float seconds)
        {
            Camera cam = Locator.GetPlayerCamera().mainCamera;
            float angle = 0f;
            // dear unity engineers pls make this easier
            Camera.CameraCallback roll = rendering => { if (rendering == cam) rendering.transform.Rotate(0f, 0f, angle, Space.Self); };
            Camera.CameraCallback unroll = rendering => { if (rendering == cam) rendering.transform.Rotate(0f, 0f, -angle, Space.Self); };

            Camera.onPreCull += roll;
            Camera.onPostRender += unroll;

            float elapsed = 0f;
            while (elapsed < seconds)
            {
                angle = 360f * Mathf.SmoothStep(0f, 1f, elapsed / seconds);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }

            Camera.onPreCull -= roll;
            Camera.onPostRender -= unroll;
        }
        private void Turn180()
        {
            OWRigidbody body = Locator.GetPlayerBody();
            if (body == null) return;

            Quaternion turned = body.transform.rotation * Quaternion.AngleAxis(180f, Vector3.up);
            body.WarpToPositionRotation(body.GetPosition(), turned);
        }
        private IEnumerator ScoutCameraEvent(float seconds) //kill meeeee this took so long
        {
            ProbeLauncher launcher = Locator.GetToolModeSwapper().GetProbeLauncher();
            if (launcher == null) yield break;

            OWCamera playerCam = Locator.GetPlayerCamera();
            AudioListener playerEars = playerCam.GetComponent<AudioListener>();
            SurveyorProbe flying = null;
            OWCamera scoutCam = null;
            AudioListener scoutEars = null;

            void Show(OWCamera camera)
            {
                playerCam.enabled = camera == playerCam;
                if (playerEars != null) playerEars.enabled = camera == playerCam;
                if (scoutCam != null) scoutCam.enabled = camera == scoutCam;
                if (scoutEars != null) scoutEars.enabled = camera == scoutCam;
                GlobalMessenger<OWCamera>.FireEvent("SwitchActiveCamera", camera);
            }

            ProbeLauncher.LaunchProbeEvent hook = probe => flying = probe;
            launcher.OnLaunchProbe += hook;

            float endsAt = Time.unscaledTime + seconds;
            while (Time.unscaledTime < endsAt)
            {
                if (flying != null && scoutCam == null)
                {
                    scoutCam = flying.GetForwardCamera().GetOWCamera();
                    scoutEars = scoutCam.GetComponent<AudioListener>() ?? scoutCam.gameObject.AddComponent<AudioListener>();
                    scoutCam.targetTexture = null;
                    Show(scoutCam);
                }
                else if (scoutCam != null && (flying == null || flying.IsRetrieved()))
                {
                    Show(playerCam);
                    scoutCam = null;
                    scoutEars = null;
                    flying = null;
                }

                yield return null;
            }

            launcher.OnLaunchProbe -= hook;
            if (scoutCam != null) Show(playerCam);
        }

        private IEnumerator AntiTiktok(float seconds)
        {
            UIPanel strip = UI.Panel("phone", 608f, 1080f, Anchor.Center);
            strip.Background = Color.black;
            strip.BorderWidth = 0f;

            UILabel text = UI.Label("phoneTxt", "Anti tiktok mode", Anchor.Center, 0, 0);
            text.Size = new Vector2(608f, 40f);
            text.FontSize = 28;
            text.Alignment = TextAnchor.MiddleCenter;

            yield return new WaitForSecondsRealtime(seconds);
            UI.Remove("phone");
            UI.Remove("phoneTxt");
        }
        private IEnumerator ThirdPerson(float seconds, float distance)
        {
            Camera cam = Locator.GetPlayerCamera().mainCamera;
            int visibleLayer = 1 << LayerMask.NameToLayer("VisibleToProbe");
            int originalMask = cam.cullingMask;
            cam.cullingMask |= visibleLayer;

            Camera.CameraCallback pull = rendering => { if (rendering == cam) rendering.transform.position -= rendering.transform.forward * distance; }; // chaos code
            Camera.CameraCallback restore = rendering => { if (rendering == cam) rendering.transform.position += rendering.transform.forward * distance; };

            Camera.onPreCull += pull;
            Camera.onPostRender += restore;

            yield return new WaitForSecondsRealtime(seconds);

            Camera.onPreCull -= pull;
            Camera.onPostRender -= restore;
            cam.cullingMask = originalMask;
        }
        IEnumerator NomaiGibberish(float seconds)
        {
            GibberishPatch.Enabled = true;
            yield return new WaitForSeconds(seconds);
            GibberishPatch.Enabled = false;
        }
        IEnumerator ScrambledHUDs(float seconds, float spread)
        {
            Dictionary<RectTransform, Vector2> original = new Dictionary<RectTransform, Vector2>();

            foreach (Canvas canvas in FindObjectsOfType<Canvas>())
            {
                if (canvas.renderMode == RenderMode.WorldSpace) continue;

                foreach (Graphic graphic in canvas.GetComponentsInChildren<Graphic>())
                {
                    RectTransform rect = graphic.rectTransform;
                    if (original.ContainsKey(rect)) continue;

                    original[rect] = rect.anchoredPosition;
                    rect.anchoredPosition += new Vector2(UnityEngine.Random.Range(-spread, spread), UnityEngine.Random.Range(-spread, spread));
                }
            }

            yield return new WaitForSecondsRealtime(seconds);

            foreach (KeyValuePair<RectTransform, Vector2> saved in original) //holy mess
            {
                if (saved.Key != null) saved.Key.anchoredPosition = saved.Value;
            }
        }
        IEnumerator NoBrakes(float seconds)
        {
            NoShipBrakePatch.Disabled = true;
            yield return new WaitForSeconds(seconds);
            NoShipBrakePatch.Disabled = false;
        }
        private IEnumerator SecondPersonCamera(float seconds) // try not to throw up from this code
        {
            Vector3 player = Locator.GetPlayerTransform().position;
            CharacterDialogueTree person = FindObjectsOfType<CharacterDialogueTree>() // find anyone that talks
                .Where(talker => !new[] { "", "SIGN", "RECORDING" }.Contains(Traverse.Create(talker).Field("_characterName").GetValue<string>() ?? "")) // confirm that they talk (i think)
                .OrderBy(talker => (talker.transform.position - player).sqrMagnitude) // are they close
                .FirstOrDefault();
            if (person == null) yield break;

            Transform face = Traverse.Create(person).Field("_attentionPoint").GetValue<Transform>(); // find their face so we can plaster our camera onto it
            Camera cam = Locator.GetPlayerCamera().mainCamera;
            Vector3 position = Vector3.zero;
            Quaternion rotation = Quaternion.identity;

            Camera.CameraCallback attach = rendering =>
            {
                if (rendering != cam || face == null) return;
                position = cam.transform.position;
                rotation = cam.transform.rotation;
                cam.transform.SetPositionAndRotation(face.position + person.transform.forward * 0.35f, person.transform.rotation);
            };

            Camera.CameraCallback detach = rendering =>
            {
                if (rendering == cam && face != null) cam.transform.SetPositionAndRotation(position, rotation);
            };

            Camera.onPreCull += attach;
            Camera.onPostRender += detach;
            yield return new WaitForSecondsRealtime(seconds);
            Camera.onPreCull -= attach;
            Camera.onPostRender -= detach;
        }
        IEnumerator NoclipEvent(float seconds)
        {
            Locator.GetPlayerBody().DisableCollisionDetection();
            yield return new WaitForSeconds(seconds);
            Locator.GetPlayerBody().EnableCollisionDetection();
        }
        private IEnumerator TeleportToSeat()
        {
            ShipCockpitController cockpit = FindObjectOfType<ShipCockpitController>();
            if (cockpit == null || PlayerState.AtFlightConsole() || PlayerState.InConversation() || PlayerState.IsInsideTheEye()) yield break;

            Transform seat = Traverse.Create(cockpit).Field("_playerAttachPoint").GetValue<PlayerAttachPoint>().transform;
            OWRigidbody player = Locator.GetPlayerBody();

            player.WarpToPositionRotation(seat.position, seat.rotation);
            player.SetVelocity(Locator.GetShipBody().GetPointVelocity(seat.position));
            yield return new WaitForFixedUpdate();

            Traverse.Create(cockpit).Method("OnPressInteract").GetValue();
        }
        public void Start()
        {
            var os = SystemInfo.operatingSystemFamily;
            // Starting here, you'll have access to OWML's mod helper.
            ModHelper.Console.WriteLine($"ChaosMod is now loaded! {System.Enum.GetValues(typeof(Events)).Length} events loaded", MessageType.Success);
            if (os != OperatingSystemFamily.Windows)
            {
                UI.Popup("nonWindowsWarning", "WARNING!\nYou are not using Windows, which this mod heavily relies on. You may encounter issues or some events skipping", "I understand, continue", 5f);
            }
            UIBar bar = UI.Bar("timer", 1f, Anchor.TopCenter, 0, 0);
            theBarButGlobalHaha = bar;
            bar.Visible = false;
            bar.StretchWidth = true;
            bar.Size = new Vector2(0f, 28f);
            bar.Text = "Next effect";

            new Harmony("Stacik.ChaosMod").PatchAll(Assembly.GetExecutingAssembly());
            LoadManager.OnCompleteSceneLoad += OnCompleteSceneLoad;

            GlobalMessenger<EyeState>.AddListener("EyeStateChanged", OnEyeStateChanged);
        }
        private void OnEyeStateChanged(EyeState state)
        {
            if (Locator.GetEyeStateManager().IsInsideTheEye())
            {
                UI.Popup("noticeOfTermination", "You have now entered an area in the Eye that will (mostly) be uncompatible with ChaosMod. Some events have been disabled");
            }
        }

        private bool InMultiplayer()
        {
            if (qsb == null)
            {
                qsb = ModHelper.Interaction.TryGetModApi<IQSBAPI>("Raicuparta.QuantumSpaceBuddies");
            }

            return qsb != null && qsb.GetIsInMultiplayer();
        }
        public bool LeaveQsbSession()
        {
            IModBehaviour qsb = ModHelper.Interaction.TryGetMod("Raicuparta.QuantumSpaceBuddies");
            if (qsb == null) return false;

            Type manager = qsb.GetType().Assembly.GetType("QSB.QSBNetworkManager");
            if (manager == null) return false;

            object instance = null;
            for (Type type = manager; type != null && instance == null; type = type.BaseType)
            {
                PropertyInfo singleton = type.GetProperty("singleton", BindingFlags.Public | BindingFlags.Static | BindingFlags.DeclaredOnly);
                if (singleton != null) instance = singleton.GetValue(null, null);
            }
            if (instance == null) return false;

            instance.GetType().GetMethod("StopHost", BindingFlags.Public | BindingFlags.Instance).Invoke(instance, null);
            LoadManager.LoadScene(OWScene.TitleScreen, LoadManager.FadeType.ToBlack, 2f, true);
            return true;
        }

        public void OnCompleteSceneLoad(OWScene previousScene, OWScene newScene)
        {
            theBarButGlobalHaha.Visible = newScene == OWScene.SolarSystem || newScene == OWScene.EyeOfTheUniverse;
            ReverseSandPatch.Reversed = false;

            if (newScene == OWScene.TitleScreen && showQsbWarning)
            {
                showQsbWarning = false;
                UI.Popup("absolutelynot", "No, I will not let you play QSB with ChaosMod\nIf you agree to potentially endure effects such as: pain, despare, depression and crashes, you may turn the protection off in settings");
            }

            if ((newScene == OWScene.SolarSystem || newScene == OWScene.EyeOfTheUniverse) && !isQSBallowed) // yandere simulator ahh code
            {
                try
                {
                    if (InMultiplayer() && LeaveQsbSession())
                    {
                        showQsbWarning = true;
                    }
                }
                catch (Exception extremelybadsituation)
                {
                    ModHelper.Console.WriteLine("qsb failed: " + extremelybadsituation.Message, MessageType.Error);
                }
            }

            UI.Remove("nice");
            if (newScene == OWScene.Credits_Final)
            {
                UI.Label("nice", "congrats you did it bro", Anchor.TopCenter, 0, 0);
            } else if (newScene == OWScene.TitleScreen) // the credits always link to the title screen
            {
                UI.Remove("nice");
                UI.Remove("hehehe");
                UI.Remove("currentEvent"); // if event takes you out it remains on screen for some reason
            }
        }

        public void OnDiedBeforeLoop()
        {
            UI.Remove("hehehe");
            //UILabel hehe = UI.Label("hehehe", "☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠☠", Anchor.TopCenter, 0, 0); // it doesnt work but thats a mystery for later
        }
    }

    public enum Events
    {
        LowGravity,
        FastForwardThirtySec,
        FakeCrash,
        BigGuy,
        TinyGuy,
        RemoveSpacesuit,
        BlowUpShip,
        FlipScreen,
        DeduceHealthBy50,
        NoSunExplosionMusic,
        BreakARandomShipPart,
        CrashTheMoon,
        DvdScreensaver,
        PlayEndTimes,
        PlayAnglerFishSFX,
        PlayAnglerFishSFX2,
        Jumpscare,
        FoxyJumpscare,
        AccelerateInDarkBramble,
        ReverseOrbits,
        Blink,
        DecreaseLoopByFiveMinutes,
        ReverseSand,
        ProxyPlanets,
        Turn180,
        TwoTimesHealth,
        DeadBatteries,
        ControlsStuck,
        CameraDoABarrelRoll,
        AntiTiktok,
        ThirdPerson,
        ScoutCamera,
        NomaiGibberish,
        ScrambledHUDs,
        NoBrakes,
        Screenshot, // this shit has a 1/1000 chance of actually working, why? i dont know
        SecondPersonCamera,
        Noclip,
        RandomDialogue,
        TeleportToSeat,
    }

    [HarmonyPatch(typeof(SandLevelController), "FixedUpdate")]
    public static class ReverseSandPatch
    {
        public static bool Reversed;

        private static readonly FieldInfo scaleCurve = AccessTools.Field(typeof(SandLevelController), "_scaleCurve");

        public static void Postfix(SandLevelController __instance)
        {
            if (!Reversed || !TimeLoop.IsTimeLoopEnabled()) return;

            AnimationCurve curve = (AnimationCurve)scaleCurve.GetValue(__instance);
            float loopMinutes = TimeLoop.GetLoopDuration() / 60f;
            float size = curve.Evaluate(Mathf.Max(0f, loopMinutes - TimeLoop.GetMinutesElapsed())); // yes
            __instance.transform.localScale = new Vector3(size, size, size);
        }
    }
    [HarmonyPatch(typeof(Flashlight), nameof(Flashlight.TurnOn))]
    public static class DeadBatteriesPatch
    {
        public static bool Disabled;

        public static bool Prefix()
        {
            if (!Disabled) return true;

            AudioSource.PlayClipAtPoint(ChaosMod.Instance.ModHelper.Assets.GetAudio("assets/no.mp3"), Locator.GetPlayerCamera().transform.position, 1f); // holy long line
            return false;
        }
    }

    [HarmonyPatch(typeof(GlobalMusicController), "UpdateEndTimesMusic")]
    public static class EndTimesMusicPatch
    {
        public static bool Prefix()
        {
            return !(TimeLoop.IsTimeLoopEnabled() && ChaosMod.Instance.silentExplodeCounter >= 3);
        }
    }

    [HarmonyPatch(typeof(DeathManager), nameof(DeathManager.KillPlayer))]
    public static class PlayerDeathPatch
    {
        public static void Prefix(DeathType deathType)
        {
            if (!TimeLoop.IsTimeLoopEnabled() && LoadManager.GetCurrentScene() != OWScene.EyeOfTheUniverse) // i think its so cool that in the ending of outer wilds when the universe goes kaboom on you it actually kills the player
            {
                ChaosMod.Instance.OnDiedBeforeLoop();
            }
        }
    }
    [HarmonyPatch(typeof(NomaiText), nameof(NomaiText.GetTextNode), new Type[] { typeof(int) })]
    public static class GibberishPatch
    {
        public static bool Enabled;

        public static void Postfix(ref string __result)
        {
            if (!Enabled || string.IsNullOrEmpty(__result)) return;

            System.Random seeded = new System.Random(__result.GetHashCode());
            StringBuilder scrambled = new StringBuilder(__result.Length);
            foreach (char letter in __result)
            {
                scrambled.Append(char.IsLetter(letter) ? (char)('a' + seeded.Next(26)) : letter);
            }

            __result = scrambled.ToString();
        }
    }
    [HarmonyPatch(typeof(OWInput), nameof(OWInput.GetValue), new System.Type[] { typeof(IInputCommands), typeof(InputMode) })]
    public static class NoShipBrakePatch
    {
        public static bool Disabled;

        public static void Postfix(IInputCommands command, ref float __result)
        {
            if (Disabled && __result < 0f && command == InputLibrary.thrustZ && PlayerState.AtFlightConsole())
            {
                __result = 0f;
            }
        }
    }

    public static class WindowMover
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct WindowRect
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out WindowRect rect);

        [DllImport("user32.dll")]
        private static extern bool SetWindowPos(IntPtr hWnd, IntPtr insertAfter, int x, int y, int width, int height, uint flags);

        [DllImport("user32.dll")]
        private static extern bool ClipCursor(IntPtr rect);

        private delegate bool EnumWindowsCallback(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsCallback callback, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder text, int maxCount);

        private static IntPtr FindGameWindow()
        {
            uint processId = (uint)Process.GetCurrentProcess().Id;
            IntPtr found = IntPtr.Zero;

            EnumWindows((hWnd, lParam) =>
            {
                uint owner;
                GetWindowThreadProcessId(hWnd, out owner);
                if (owner != processId || !IsWindowVisible(hWnd)) return true;

                StringBuilder className = new StringBuilder(64);
                GetClassName(hWnd, className, className.Capacity);
                if (className.ToString() != "UnityWndClass") return true;

                found = hWnd;
                return false;
            }, IntPtr.Zero);

            return found != IntPtr.Zero ? found : Process.GetCurrentProcess().MainWindowHandle;
        }

        public static void ReleaseCursor()
        {
            try
            {
                ClipCursor(IntPtr.Zero);
            }
            catch (DllNotFoundException)
            {
            }
        }

        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOZORDER = 0x0004;

        public static bool TryGetRect(out int x, out int y, out int width, out int height)
        {
            x = 0;
            y = 0;
            width = 0;
            height = 0;

            try
            {
                WindowRect rect;
                if (!GetWindowRect(FindGameWindow(), out rect)) return false;

                x = rect.Left;
                y = rect.Top;
                width = rect.Right - rect.Left;
                height = rect.Bottom - rect.Top;
                return true;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
        }

        public static bool TryGetPosition(out int x, out int y)
        {
            x = 0;
            y = 0;

            try
            {
                WindowRect rect;
                if (!GetWindowRect(FindGameWindow(), out rect)) return false;

                x = rect.Left;
                y = rect.Top;
                return true;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
        }

        public static bool TryMove(int x, int y)
        {
            try
            {
                return SetWindowPos(FindGameWindow(), IntPtr.Zero, x, y, 0, 0, SWP_NOSIZE | SWP_NOZORDER);
            }
            catch (DllNotFoundException)
            {
                return false;
            }
        }
    }

    public static class WindowsMessageBox
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int MessageBoxW(
            IntPtr hWnd,
            string text,
            string caption,
            uint type
        );

        private const uint MB_OK = 0x00;
        private const uint MB_ICONERROR = 0x10;
        private const uint MB_SETFOREGROUND = 0x10000;
        private const uint MB_TOPMOST = 0x40000;
        private const int IDOK = 1;

        public static bool ShowError(string message, string title = "Outer Wilds")
        {
            try
            {
                int result = MessageBoxW(
                    IntPtr.Zero,
                    message,
                    title,
                    MB_OK | MB_ICONERROR | MB_SETFOREGROUND | MB_TOPMOST
                );

                return result == IDOK;
            }
            catch (DllNotFoundException)
            {
                return false;
            }
            catch (EntryPointNotFoundException)
            {
                return false;
            }
        }
    }

    public interface IQSBAPI
    {
        bool GetIsInMultiplayer();
        bool GetIsHost();
    }
}
