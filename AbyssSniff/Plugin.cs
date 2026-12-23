using System;
using System.Collections.Generic;
using System.IO;
using AbyssSniff.Patches;
using AbyssSniff.Reroll;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using Il2CppInterop.Runtime;
using Il2CppInterop.Runtime.Injection;
using Il2CppInterop.Runtime.InteropTypes;
using Project.Ingame;
using UnityEngine;

namespace AbyssSniff;

[BepInPlugin("AbyssSniff", "AbyssSniff", "1.6.4")]
public class Plugin : BasePlugin
{
    public new static ManualLogSource Log;

    public static string LogDir;

    public static bool ConsoleLogEnabled = true;

    public static string PluginDir => Path.Combine(Paths.PluginPath, "AbyssSniff");

    public static string DataDir => Path.Combine(PluginDir, "data");

    public static bool FileLogEnabled => false;

    public static string DataPath(string fileName)
    {
        return Path.Combine(DataDir, fileName);
    }

    public override void Load()
    {
        Log = base.Log;
        Directory.CreateDirectory(PluginDir);
        Directory.CreateDirectory(DataDir);
        LogDir = Path.Combine(DataDir, "dumps");
        Directory.CreateDirectory(LogDir);
        LogBoth("AbyssSniff v1.6.4 (Crystal + DPS Only) loaded");

        // 啟用自動放水晶（Mana > 4、參與人數滿、冷卻 3 秒、繁日雙語白名單）
        RerollToggles.ForceChain = true;
        ForceChainAuto.Configure(
            minMana: 4f,
            requireFullChain: true,
            minChainNum: 0,
            cooldownSec: 3f,
            allowNames: new System.Collections.Generic.List<string>
            {
                "衝擊的魔力水晶",
                "情熱のマナクリスタル",
                "衝撃のマナクリスタル",
                "情熱的魔力水晶"
            }
        );

        // 啟動 DPS 傷害統計
        DpsProbePatch.Initialize();

        // 掛載獨立循環器與 UI 渲染器
        ClassInjector.RegisterTypeInIl2Cpp<CrystalAutoRunner>();
        var go = new GameObject("AbyssSniff_CrystalRunner");
        UnityEngine.Object.DontDestroyOnLoad(go);
        go.hideFlags = HideFlags.HideAndDontSave;
        go.AddComponent<CrystalAutoRunner>();
    }

    public static void LogBoth(string msg)
    {
        if (ConsoleLogEnabled)
        {
            Log.LogInfo(msg);
        }
    }

    public static void WarnBoth(string msg)
    {
        if (ConsoleLogEnabled)
        {
            Log.LogWarning(msg);
        }
    }

    public static void ErrorBoth(string msg)
    {
        Log.LogError(msg);
    }
}

public class CrystalAutoRunner : MonoBehaviour
{
    private bool _wasInBattle = false;
    private float _battleCheckTimer = 0f;

    public CrystalAutoRunner(IntPtr ptr) : base(ptr) { }

    private void Update()
    {
        // 每 0.3 秒偵測戰鬥 UI (BottomRightView) 狀態，戰鬥開始瞬間自動歸零 DPS
        _battleCheckTimer += Time.deltaTime;
        if (_battleCheckTimer >= 0.3f)
        {
            _battleCheckTimer = 0f;
            bool inBattle = IsInBattle();
            if (inBattle && !_wasInBattle)
            {
                DpsProbePatch.Reset("Battle Start");
                Plugin.LogBoth("[DpsProbe] 偵測到新戰鬥開始，已自動歸零 DPS 統計");
            }
            _wasInBattle = inBattle;
        }

        // F5 手動歸零 DPS 統計
        if (Input.GetKeyDown(KeyCode.F5))
        {
            DpsProbePatch.Reset("F5 Manual");
            Plugin.LogBoth("[DpsProbe] 已手動歸零 DPS 統計");
        }

        // F6 切換自動放水晶
        if (Input.GetKeyDown(KeyCode.F6))
        {
            RerollToggles.ForceChain = !RerollToggles.ForceChain;
            Plugin.LogBoth("[Chain] 自動放水晶切換為: " + (RerollToggles.ForceChain ? "ON" : "OFF"));
        }

        // F12 切換 DPS 面板顯示/隱藏，F1/F2 切換排序
        if (Input.GetKeyDown(KeyCode.F12))
        {
            DpsOverlay.Toggle();
        }
        if (Input.GetKeyDown(KeyCode.F1))
        {
            DpsOverlay.SetSort(DpsOverlay.SortKey.Total);
        }
        if (Input.GetKeyDown(KeyCode.F2))
        {
            DpsOverlay.SetSort(DpsOverlay.SortKey.Boss);
        }

        ForceChainAuto.Tick();
    }

    private static bool IsInBattle()
    {
        try
        {
            var arr = Resources.FindObjectsOfTypeAll(Il2CppType.Of<BottomRightView>());
            if (arr == null) return false;
            for (int i = 0; i < arr.Length; i++)
            {
                var view = arr[i]?.TryCast<BottomRightView>();
                if ((UnityEngine.Object)view != (UnityEngine.Object)null &&
                    (UnityEngine.Object)view.gameObject != (UnityEngine.Object)null &&
                    view.gameObject.activeInHierarchy)
                {
                    return true;
                }
            }
        }
        catch { }
        return false;
    }

    private void OnGUI()
    {
        // 渲染 DPS 傷害統計面板
        DpsOverlay.OnGUI();

        // 右上角顯示極簡狀態小按鈕
        GUI.Box(new Rect(Screen.width - 175, 10, 165, 32), "");
        string label = RerollToggles.ForceChain ? "自動水晶: ON (F6)" : "自動水晶: OFF (F6)";
        if (GUI.Button(new Rect(Screen.width - 170, 13, 155, 26), label))
        {
            RerollToggles.ForceChain = !RerollToggles.ForceChain;
        }
    }
}
