using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using AbyssSniff.Patches;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Project.Ingame;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace AbyssSniff.Reroll;

public static class ForceChainAuto
{
    public static float MinMana = 4f;
    public static bool RequireFullChain = true;
    public static int MinChainNum;
    public static float CooldownSec = 3f;
    public static System.Collections.Generic.List<string> AllowNames = new System.Collections.Generic.List<string> { "情熱のマナクリスタル", "衝撃のマナクリスタル" };

    private const float SelectSettleSec = 0.35f;
    private const float SelectTimeoutSec = 3f;
    private static float _tickTimer;
    private static float _lastFire;
    private static float _selectedAt;
    private static string _pendingName;
    private static float _lastHeartbeat;
    private static float _lastReadWarn;
    private static float _gateSweepAt;
    private static float _lastGateHint;

    public static void Configure(float minMana, bool requireFullChain, int minChainNum, float cooldownSec, System.Collections.Generic.List<string> allowNames)
    {
        MinMana = minMana;
        RequireFullChain = requireFullChain;
        MinChainNum = minChainNum;
        if (cooldownSec > 0f) CooldownSec = cooldownSec;
        if (allowNames != null)
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (string allowName in allowNames)
            {
                if (!string.IsNullOrWhiteSpace(allowName)) list.Add(allowName.Trim());
            }
            AllowNames = list;
        }
        Plugin.LogBoth($"[Chain] 自動水晶已配置：マナ>{MinMana:0.##}，冷卻 {CooldownSec:0.#}s");
    }

    private static bool NameAllowed(string name)
    {
        if (AllowNames == null || AllowNames.Count == 0) return true;
        if (string.IsNullOrEmpty(name)) return false;
        foreach (string allowName in AllowNames)
        {
            if (name.IndexOf(allowName, StringComparison.Ordinal) >= 0) return true;
        }
        return false;
    }

    public static void Tick()
    {
        try
        {
            _tickTimer += Time.deltaTime;
            if (_tickTimer < 0.25f) return;
            _tickTimer = 0f;
            if (!RerollToggles.ForceChain) { HintWhyIdle(); return; }
            if (_pendingName != null) { HandleConfirm(); return; }
            if (Time.time - _lastFire >= CooldownSec) TrySelect();
        }
        catch (Exception ex) { Plugin.ErrorBoth("[Chain] Tick error: " + ex.Message); }
    }

    private static void HintWhyIdle()
    {
        if (Time.time - _gateSweepAt < 5f) return;
        _gateSweepAt = Time.time;
        if (Time.time - _lastGateHint >= 30f && (UnityEngine.Object)FindActive<ManaGemView>() != (UnityEngine.Object)null)
        {
            _lastGateHint = Time.time;
            Plugin.WarnBoth("[Chain] 目前自動放水晶為 OFF，按右上角按鈕或 F6 開啟。");
        }
    }

    private static void HandleConfirm()
    {
        if (Time.time - _selectedAt > 3f)
        {
            _pendingName = null;
            _lastFire = Time.time;
            return;
        }
        if (Time.time - _selectedAt < 0.35f) return;
        ManaGemExecView val = FindActive<ManaGemExecView>();
        if ((UnityEngine.Object)val != (UnityEngine.Object)null && ClickAppButton(ReadMember(val, "_execArea"), "_execArea"))
        {
            Plugin.WarnBoth("[Chain] 施放「" + _pendingName + "」完成。");
            _pendingName = null;
            _lastFire = Time.time;
        }
    }
    private static void TrySelect()
    {
        Il2CppReferenceArray<UnityEngine.Object> val = HookProfiler.Sweep(Il2CppType.Of<ManaGemView>());
        if (val == null) return;
        int num = -1, num2 = -1, num3 = int.MaxValue;
        ManaGemView obj = null;
        string text = null;
        var list = new System.Collections.Generic.List<string>();
        for (int i = 0; i < ((Il2CppArrayBase<UnityEngine.Object>)(object)val).Length; i++)
        {
            ManaGemView val2;
            try { val2 = ((Il2CppObjectBase)((Il2CppArrayBase<UnityEngine.Object>)(object)val)[i]).TryCast<ManaGemView>(); }
            catch { continue; }
            if ((UnityEngine.Object)val2 == (UnityEngine.Object)null) continue;
            try { if ((UnityEngine.Object)((Component)val2).gameObject == (UnityEngine.Object)null || !((Component)val2).gameObject.activeInHierarchy) continue; }
            catch { continue; }

            object obj4 = ReadMember(val2, "_manaGemData");
            if (obj4 != null && !IsTrue(ReadMember(obj4, "IsEmpty")))
            {
                string text2 = ReadMember(obj4, "Name") as string;
                int num4 = ToInt(ReadMember(obj4, "Cost"), -1);
                object obj5 = ReadMember(val2, "_viewModel");
                float num5 = ReadMana(obj5);
                int num6 = ToInt(ReactiveValue(ReadMember(obj5, "RuntimeCurrentChainNum")), -1);
                int num7 = ToInt(ReactiveValue(ReadMember(obj5, "RuntimeMaxChainNum")), -1);
                if (num7 <= 0) num7 = ToInt(ReadMember(obj4, "MaxChainNum"), -1);
                bool flag = IsClickable(ReadMember(val2, "_manaGemButton"));
                bool flag2 = NameAllowed(text2);
                int num8 = ((MinChainNum > 0) ? MinChainNum : ((!RequireFullChain) ? 1 : num7));
                list.Add($"'{text2}' cost{num4} 參與{num6}/{num7} マナ{num5:0.##}");
                if (flag2 && !(num5 < 0f) && num6 >= 0 && num8 > 0 && flag && !(num5 <= MinMana) && !(num5 < (float)num4) && num6 >= num8 && (num6 > num2 || (num6 == num2 && num4 < num3)))
                {
                    num2 = num6; num3 = num4; num = i; obj = val2; text = text2;
                }
            }
        }
        if (num >= 0 && ClickAppButton(ReadMember(obj, "_manaGemButton"), "_manaGemButton"))
        {
            _pendingName = text ?? "?";
            _selectedAt = Time.time;
            Plugin.WarnBoth("[Chain] 選取水晶「" + _pendingName + "」");
        }
    }

    private static float ReadMana(object viewModel)
    {
        object obj = ReadMember(viewModel, "_manaGemEnergy");
        object obj2 = (obj != null) ? (ReadMember(obj, "ManaEnergy") ?? Invoke(obj, "get_ManaEnergy")) : null;
        float num = ToFloat(ReactiveValue(obj2), -1f);
        return (num >= 0f) ? num : ReadManaFromUi();
    }

    private static float ReadManaFromUi()
    {
        try
        {
            BottomRightView val = FindActive<BottomRightView>();
            if ((UnityEngine.Object)val == (UnityEngine.Object)null) return -1f;
            object obj = ReadMember(ReadMember(val, "_manaGemEnergyView"), "_text");
            TMP_Text val2 = (TMP_Text)((obj is TMP_Text) ? obj : null);
            if ((UnityEngine.Object)val2 == (UnityEngine.Object)null || string.IsNullOrEmpty(val2.text)) return -1f;
            StringBuilder sb = new StringBuilder();
            foreach (char c in val2.text)
            {
                if ((c >= '0' && c <= '9') || c == '.') sb.Append(c);
                else if (c >= '０' && c <= '９') sb.Append((char)(c - 65296 + 48));
            }
            if (sb.Length > 0 && float.TryParse(sb.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out var res)) return res;
        }
        catch { }
        return -1f;
    }

    private static object ReactiveValue(object reactive)
    {
        if (reactive == null) return null;
        try
        {
            System.Type type = reactive.GetType();
            var prop = type.GetProperty("Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (prop != null) return prop.GetValue(reactive);
            var meth = type.GetMethod("get_Value", BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            if (meth != null) return meth.Invoke(reactive, null);
        }
        catch { }
        return null;
    }

    private static bool IsClickable(object appButton)
    {
        Button val = ButtonOf(appButton);
        if ((UnityEngine.Object)val == (UnityEngine.Object)null) return false;
        try
        {
            GameObject go = ((Component)val).gameObject;
            return (UnityEngine.Object)go != (UnityEngine.Object)null && go.activeInHierarchy && ((Behaviour)val).isActiveAndEnabled && ((Selectable)val).interactable;
        }
        catch { return false; }
    }

    private static bool ClickAppButton(object appButton, string what)
    {
        Button val = ButtonOf(appButton);
        if ((UnityEngine.Object)val == (UnityEngine.Object)null || !IsClickable(appButton)) return false;
        try
        {
            var clickEvent = typeof(Button).GetProperty("onClick")?.GetValue(val) as UnityEvent;
            clickEvent?.Invoke();
            return true;
        }
        catch (Exception ex) { Plugin.ErrorBoth("[Chain] 點擊失敗：" + ex.Message); return false; }
    }

    private static Button ButtonOf(object appButton)
    {
        if (appButton == null) return null;
        if (appButton is Button b) return b;
        try
        {
            if (appButton is Il2CppObjectBase ib)
            {
                Button val3 = ib.TryCast<Button>();
                if ((UnityEngine.Object)val3 != (UnityEngine.Object)null) return val3;
            }
            if (appButton is MonoBehaviour mb && (UnityEngine.Object)mb != (UnityEngine.Object)null)
            {
                GameObject go = ((Component)mb).gameObject;
                return go.GetComponent<Button>() ?? go.GetComponentInChildren<Button>(true);
            }
        }
        catch { }
        return null;
    }

    private static object ReadMember(object obj, string name)
    {
        if (obj == null) return null;
        try
        {
            System.Type type = obj.GetType();
            return type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj)
                ?? type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic)?.GetValue(obj);
        }
        catch { return null; }
    }

    private static object Invoke(object obj, string method)
    {
        if (obj == null) return null;
        try { return obj.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, System.Type.EmptyTypes, null)?.Invoke(obj, null); }
        catch { return null; }
    }

    private static bool IsTrue(object v) => v is bool b && b;
    private static int ToInt(object v, int fallback) => v is int i ? i : v is long l ? (int)l : v is float f ? (int)f : v is double d ? (int)d : fallback;
    private static float ToFloat(object v, float fallback) => v is float f ? f : v is double d ? (float)d : v is int i ? i : v is long l ? l : fallback;

    private static T FindActive<T>() where T : UnityEngine.Object
    {
        try
        {
            Il2CppReferenceArray<UnityEngine.Object> val = HookProfiler.Sweep(Il2CppType.Of<T>());
            if (val == null) return default;
            for (int i = 0; i < ((Il2CppArrayBase<UnityEngine.Object>)(object)val).Length; i++)
            {
                T val2;
                try { val2 = ((Il2CppObjectBase)((Il2CppArrayBase<UnityEngine.Object>)(object)val)[i]).TryCast<T>(); }
                catch { continue; }
                if ((UnityEngine.Object)val2 == (UnityEngine.Object)null) continue;
                MonoBehaviour val3 = (val2 is MonoBehaviour mb) ? mb : null;
                try
                {
                    if ((UnityEngine.Object)val3 != (UnityEngine.Object)null && (UnityEngine.Object)((Component)val3).gameObject != (UnityEngine.Object)null && ((Component)val3).gameObject.activeInHierarchy)
                        return val2;
                }
                catch { }
            }
        }
        catch { }
        return default;
    }
}
