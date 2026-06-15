using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using System.Reflection;
using UnityEngine;

namespace ConfigurableFire
{
    [BepInPlugin("goonlou.ConfigurableFire", "Configurable Fire", "0.2.0")]
    public class ConfigurableFire : BaseUnityPlugin
    {
        private static ConfigurableFire context;

        public static ConfigEntry<bool> modEnabled;
        public static ConfigEntry<bool> allNoFuel;
        public static ConfigEntry<bool> dropFuel;
        public static ConfigEntry<bool> extinguishableFires;
        public static ConfigEntry<string> toggleFireKey;

        //public static void Debugger(string str = "") { Debug.Log($"\n{typeof(ConfigurableFire).Namespace}:\n\t{str}"); }

        private void Awake()
        {
            context = this;
            allNoFuel = Config.Bind<bool>("00_General", "all_Nofuel", false, "Allow all fires to burn without fuel");
            dropFuel = Config.Bind<bool>("00_General", "dropFuel", true, "Allow for used fuel over the start fuel count to drop on break");
            extinguishableFires = Config.Bind<bool>("00_General", "ExtinguishableFires", true, "Allow all fires to be extinguishable");
            toggleFireKey = Config.Bind<string>("00_General", "toggleFireKey", "G", "Modifier key to toggle fires on and off. Use https://docs.unity3d.com/Manual/ConventionalGameInput.html");

            modEnabled = Config.Bind<bool>("00_General", "Enabled", true, "Enable this mod");
            if (!modEnabled.Value) return;

            foreach (FireConfigProfile profile in FireConfigProfile.Profiles)
            {
                BindFireProfile(profile);
            }

            Harmony.CreateAndPatchAll(Assembly.GetExecutingAssembly(), null);
        }

        private void BindFireProfile(FireConfigProfile profile)
        {
            Config.Bind<bool>(profile.Section, profile.NoFuelKey, false, "Allow " + profile.DisplayName + " to burn without fuel");
            Config.Bind<string>(profile.Section, profile.FuelTypeKey, profile.DefaultFuel, "Fuel type for " + profile.DisplayName + ". Swap with any Prefab Name https://github.com/Valheim-Modding/Wiki/wiki/ObjectDB-Table");
            Config.Bind<float>(profile.Section, profile.MaxFuelKey, profile.DefaultMaxFuel, "Maximum fuel level for " + profile.DisplayName);
            Config.Bind<float>(profile.Section, profile.StartFuelKey, profile.DefaultStartFuel, "Start fuel level for " + profile.DisplayName);
            Config.Bind<float>(profile.Section, profile.FuelTimeToBurnKey, profile.DefaultFuelTimeToBurn, "Time for " + profile.DisplayName + " to burn 1 fuel (sec)");
        }

        private void Update()
        {
            if (!modEnabled.Value || !extinguishableFires.Value || Player.m_localPlayer == null) return;

            if (Input.GetKeyDown(toggleFireKey.Value.ToLower()))
            {
                try
                {
                    GameObject hoverObj = Player.m_localPlayer.GetHoverObject();
                    ConfigureFuelComponent configureFuelComponent;
                    if (!TryGetConfigureFuelComponent(hoverObj, out configureFuelComponent))
                    {
                        return;
                    }

                    if (configureFuelComponent.GetCurrentFuel() <= 0f)
                    {
                        Player.m_localPlayer.Message(MessageHud.MessageType.Center, Localization.instance.Localize("Add Fuel To Light Fire"));
                    }
                    else
                    {
                        configureFuelComponent.SetToggledOn(!configureFuelComponent.GetToggledOn());                        
                        TriggerInteractAnimation(Player.m_localPlayer);
                    }

                    ZNetView m_nview = configureFuelComponent.gameObject.GetComponent<ZNetView>();
                    m_nview.GetZDO().Set("toggleState", configureFuelComponent.GetToggledOn());
                } catch { 
                    //Do Nothing
                }
            }
        }

        private static bool TryGetConfigureFuelComponent(GameObject hoverObj, out ConfigureFuelComponent configureFuelComponent)
        {
            configureFuelComponent = null;
            while (hoverObj != null)
            {
                configureFuelComponent = hoverObj.GetComponent<ConfigureFuelComponent>();
                if (configureFuelComponent != null)
                {
                    return true;
                }

                Transform parent = hoverObj.transform.parent;
                hoverObj = parent == null ? null : parent.gameObject;
            }

            return false;
        }

        private static void TriggerInteractAnimation(Player player)
        {
            FieldInfo animationField = typeof(Player).GetField("m_zanim", BindingFlags.NonPublic | BindingFlags.Instance);
            if (animationField == null)
            {
                return;
            }

            ZSyncAnimation animation = animationField.GetValue(player) as ZSyncAnimation;
            if (animation != null)
            {
                animation.SetTrigger("interact");
            }
        }

        [HarmonyPatch(typeof(Fireplace), "Awake")]
        static class Fireplace_Awake_Patch
        {
            public static ConfigEntry<bool> fireNoFuel;
            public static ConfigEntry<string> fireFuelType;
            public static ConfigEntry<float> fireMaxFuel;
            public static ConfigEntry<float> fireStartFuel;
            public static ConfigEntry<float> fireFuelTimeToBurn;

            static void Prefix(Fireplace __instance, ref float ___m_maxFuel, ref float ___m_startFuel, ref float ___m_secPerFuel)
            {
                if (!modEnabled.Value) return;

                FireConfigProfile profile = FireConfigProfile.Match(__instance.name);

                if (profile != null)
                {
                    ConfigureFuelComponent configureFuelComponent = __instance.gameObject.AddComponent<ConfigureFuelComponent>();
                    if (!allNoFuel.Value)
                    {
                        context.Config.TryGetEntry<bool>(profile.Section, profile.NoFuelKey, out fireNoFuel);

                        if (fireNoFuel == null || !fireNoFuel.Value)
                        {
                            context.Config.TryGetEntry<string>(profile.Section, profile.FuelTypeKey, out fireFuelType);
                            context.Config.TryGetEntry<float>(profile.Section, profile.MaxFuelKey, out fireMaxFuel);
                            context.Config.TryGetEntry<float>(profile.Section, profile.StartFuelKey, out fireStartFuel);
                            context.Config.TryGetEntry<float>(profile.Section, profile.FuelTimeToBurnKey, out fireFuelTimeToBurn);

                            if (fireFuelType != null && ZNetScene.instance != null)
                            {
                                GameObject newFuelObject = ZNetScene.instance.GetPrefab(fireFuelType.Value);
                                if (newFuelObject != null)
                                {
                                    ItemDrop newFuel = newFuelObject.GetComponent<ItemDrop>();
                                    if (newFuel != null && __instance.m_fuelItem != newFuel)
                                    {
                                        __instance.m_fuelItem = newFuel;
                                    }
                                }
                            }
                            if (fireMaxFuel != null && ___m_maxFuel != fireMaxFuel.Value)
                            {
                                ___m_maxFuel = fireMaxFuel.Value;
                            }
                            if (fireStartFuel != null && ___m_startFuel != fireStartFuel.Value)
                            {
                                ___m_startFuel = fireStartFuel.Value;
                            }
                            if (fireFuelTimeToBurn != null && ___m_secPerFuel != fireFuelTimeToBurn.Value)
                            {
                                ___m_secPerFuel = fireFuelTimeToBurn.Value;
                            }
                        }
                        else
                        {
                            ___m_startFuel = ___m_maxFuel;
                            configureFuelComponent.SetDoesNotRequireFuel(true);
                        }
                    }
                    else
                    {
                        ___m_startFuel = ___m_maxFuel;
                        configureFuelComponent.SetDoesNotRequireFuel(true);
                    }
                    
                    if (__instance.m_fuelItem != null)
                    {
                        configureFuelComponent.SetFuelType(__instance.m_fuelItem.gameObject);
                    }
                    configureFuelComponent.SetStartFuel(___m_startFuel);

                    if (extinguishableFires.Value)
                    {
                        try
                        {
                            ZNetView m_nview = __instance.gameObject.GetComponent<ZNetView>();
                            configureFuelComponent.SetToggledOn(m_nview.GetZDO().GetBool("toggleState"));
                        }
                        catch { }
                    }
                }
            }
        }

        [HarmonyPatch(typeof(Fireplace), "Interact")]
        static class Fireplace_Interact_Patch
        {
            static bool Prefix(Fireplace __instance, Humanoid user, bool hold, ref bool __result, ZNetView ___m_nview)
            {
                if (hold)
                {
                    return false;
                }
                if (modEnabled.Value && __instance.gameObject.GetComponent<ConfigureFuelComponent>() != null)
                {
                    ConfigureFuelComponent configureFuelComponent = __instance.gameObject.GetComponent<ConfigureFuelComponent>();
                    if (configureFuelComponent != null)
                    {
                        if (configureFuelComponent.GetDoesNotRequireFuel())
                        {
                            user.Message(MessageHud.MessageType.Center, Localization.instance.Localize("Fire Does Not Require Fuel"));
                            __result = false;
                            return false;
                        }
                        if (extinguishableFires.Value && !configureFuelComponent.GetToggledOn())
                        {
                            Inventory inventory = user.GetInventory();
                            if (inventory != null)
                            {
                                if (inventory.HaveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name))
                                {
                                    if (configureFuelComponent.gameObject.GetComponent<ZNetView>().GetZDO().GetFloat("fuel") > __instance.m_maxFuel -1f)
                                    {
                                        user.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_cantaddmore", __instance.m_fuelItem.m_itemData.m_shared.m_name));
                                        __result = false;
                                        return false;
                                    }
                                    else
                                    {
                                        user.Message(MessageHud.MessageType.Center, Localization.instance.Localize("$msg_fireadding", __instance.m_fuelItem.m_itemData.m_shared.m_name));
                                        inventory.RemoveItem(__instance.m_fuelItem.m_itemData.m_shared.m_name, 1);
                                        ___m_nview.InvokeRPC("AddFuel");
                                        __result = true;
                                        return false;
                                    }
                                }
                                user.Message(MessageHud.MessageType.Center, "$msg_outof " + __instance.m_fuelItem.m_itemData.m_shared.m_name);
                                __result = false;
                                return false;
                            }
                        }
                    }
                }
                return true;               
            }
        }

        [HarmonyPatch(typeof(Fireplace), "UpdateFireplace")]
        static class Fireplace_UpdateFireplace_Patch
        {
            static void Prefix(Fireplace __instance)
            {
                if (modEnabled.Value && __instance.gameObject.GetComponent<ConfigureFuelComponent>() != null)
                {
                    ConfigureFuelComponent configureFuelComponent = __instance.gameObject.GetComponent<ConfigureFuelComponent>();
                    configureFuelComponent.SetCurrentFuel(configureFuelComponent.gameObject.GetComponent<ZNetView>().GetZDO().GetFloat("fuel"));
                    if (extinguishableFires.Value && configureFuelComponent.GetToggledOn())
                    {
                        if (configureFuelComponent.gameObject.GetComponent<ZNetView>().GetZDO().GetFloat("fuel") <= 0f) configureFuelComponent.SetToggledOn(false);
                    }                    
                }
            }
        }

        [HarmonyPatch(typeof(Fireplace), "IsBurning")]
        static class Fireplace_IsBurning_Patch
        {
            static bool Prefix(Fireplace __instance, ref bool __result)
            {
                if (modEnabled.Value && __instance.gameObject.GetComponent<ConfigureFuelComponent>() != null)
                {
                    ConfigureFuelComponent configureFuelComponent = __instance.gameObject.GetComponent<ConfigureFuelComponent>();
                    if (!configureFuelComponent.GetToggledOn())
                    {
                        __result = false;
                        return false;
                    }
                }
                return true;
            }
        }

        [HarmonyPatch(typeof(Fireplace), "GetHoverText")]
        static class Fireplace_GetHoverText_Patch
        {
            static void Postfix(Fireplace __instance, ref string __result, ZNetView ___m_nview)
            {
                if (modEnabled.Value && __instance.gameObject.GetComponent<ConfigureFuelComponent>() != null)
                {
                    ConfigureFuelComponent configureFuelComponent = __instance.gameObject.GetComponent<ConfigureFuelComponent>();
                    if (configureFuelComponent != null)
                    {
                        if (extinguishableFires.Value)
                        {
                            float @float = ___m_nview.GetZDO().GetFloat("fuel");
                            string str = "Extinguish Fire";
                            string colour = "yellow";

                            if (configureFuelComponent.GetDoesNotRequireFuel())
                            {
                                if (!configureFuelComponent.GetToggledOn()) str = "Light Fire";
                                __result = Localization.instance.Localize(__instance.m_name + " ( \u221E )\n[<color=" + colour + "><b>" + toggleFireKey.Value + "</b></color>] " + str + "\n[<color=yellow><b>1-8</b></color>] $piece_useitem");
                                return;
                            }

                            if (!configureFuelComponent.GetToggledOn()) str = "Light Fire";
                            if (configureFuelComponent.gameObject.GetComponent<ZNetView>().GetZDO().GetFloat("fuel") <= 0f) colour = "grey";

                            __result = Localization.instance.Localize(__instance.m_name + " ( $piece_fire_fuel " + Mathf.Ceil(@float) + "/" + (int)__instance.m_maxFuel + " )\n[<color=yellow><b>$KEY_Use</b></color>] $piece_use " + __instance.m_fuelItem.m_itemData.m_shared.m_name + "\n[<color=" + colour + "><b>" + toggleFireKey.Value + "</b></color>] " + str + "\n[<color=yellow><b>1-8</b></color>] $piece_useitem");
                            return;

                        }

                        if (configureFuelComponent.GetDoesNotRequireFuel())
                        {
                            __result = Localization.instance.Localize(__instance.m_name + " ( \u221E )\n[<color=yellow><b>1-8</b></color>] $piece_useitem");
                            return;
                        }
                    }
                }
            }
        }

        [HarmonyPatch(typeof(WearNTear), "Destroy")]
        static class WearNTear_Destroy_Patch
        {
            static void Prefix(WearNTear __instance)
            {
                if (modEnabled.Value && dropFuel.Value)
                {
                    ConfigureFuelComponent configureFuelComponent = __instance.gameObject.GetComponent<ConfigureFuelComponent>();
                    if (configureFuelComponent != null) configureFuelComponent.Destroy();
                }
            }
        }

        [HarmonyPatch(typeof(ZNetScene), "Shutdown")]
        static class ZNetScene_Shutdown_Patch
        {
            static void Prefix()
            {
                if (modEnabled.Value)
                {
                    ConfigureFuelComponent[] configureFuelComponents = FindObjectsOfType<ConfigureFuelComponent>();
                    foreach (ConfigureFuelComponent configureFuelComponent in configureFuelComponents)
                    {
                        ZNetView zNetView = configureFuelComponent.gameObject.GetComponent<ZNetView>();
                        zNetView.GetZDO().Set("toggleState", configureFuelComponent.GetToggledOn());
                    }
                }
            }
        }

        public class ConfigureFuelComponent : MonoBehaviour
        {
            private bool toggledOn = true;
            private bool doesNotRequireFuel = false;
            private float currentFuel = 0f;
            private float startFuel = 0f;
            private GameObject fuelType;

            public bool GetToggledOn() { return toggledOn; }
            public void SetToggledOn(bool togOn) { toggledOn = togOn; }

            public bool GetDoesNotRequireFuel() { return doesNotRequireFuel; }
            public void SetDoesNotRequireFuel(bool reqFuel) { doesNotRequireFuel = reqFuel; }

            public float GetCurrentFuel() { return currentFuel; }
            public void SetCurrentFuel(float curFuel) { currentFuel = curFuel; }

            public void SetStartFuel(float strtFuel) { startFuel = strtFuel; }
            public void SetFuelType(GameObject fueltyp) { fuelType = fueltyp; }

            public void Destroy()
            {
                if (!doesNotRequireFuel && fuelType != null)
                {
                    int count = (int)(currentFuel - startFuel);
                    while (count > 0)
                    {
                        ItemDrop component = Object.Instantiate(fuelType, this.transform.position + Vector3.up, Quaternion.identity).GetComponent<ItemDrop>();
                        component.SetStack(Mathf.Min(count, component.m_itemData.m_shared.m_maxStackSize));
                        count -= component.m_itemData.m_stack;
                    }
                }
            }
        }
    }
}