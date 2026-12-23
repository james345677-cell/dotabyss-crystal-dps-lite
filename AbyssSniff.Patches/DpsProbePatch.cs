using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using HarmonyLib;
using UnityEngine;

namespace AbyssSniff.Patches;

public static class DpsProbePatch
{
	private sealed class Bucket
	{
		public string SourceType;

		public string Skill;

		public bool IsSummon;

		public bool ToBoss;

		public bool IsCont;

		public string OwnerName;

		public int OwnerId;

		public string ExecTag;

		public long Sum;

		public long Count;

		public long Crit;
	}

	private enum CharaBreakdown
	{
		Normal,
		Skill,
		Chain,
		Special,
		Continuation,
		Other
	}

	public sealed class CharRow
	{
		public string Name;

		public string AssetId;

		public long Total;

		public long Boss;

		public long Chara;

		public long Pursuit;

		public long Summon;

		public long Normal;

		public long SkillD;

		public long Chain;

		public long Special;

		public long Continuation;

		public long Other;

		public long AttackContinuous;
	}

	public sealed class Snapshot
	{
		public List<CharRow> Chars = new System.Collections.Generic.List<CharRow>();

		public long Mana;

		public long ManaBoss;

		public long Other;

		public long OtherBoss;

		public long TeamTotal;

		public long Hits;
	}

	private static Harmony _harmony;

	private static readonly string LogPath = Plugin.DataPath("dps_probe.log");

	private static readonly object _lock = new object();

	private static volatile bool _dumpEnabled;

	public static volatile bool Enabled = true;

	private static Type _damageAttrType;

	private static Type _charStatusType;

	private static Type _disasterBossType;

	private static MethodInfo _mValue;

	private static MethodInfo _mOwner;

	private static MethodInfo _mExec;

	private static MethodInfo _mTarget;

	private static MethodInfo _mActionSrc;

	private static MethodInfo _mSkillType;

	private static MethodInfo _mIsCont;

	private static MethodInfo _mIsCrit;

	private static MethodInfo _mSourceType;

	private static MethodInfo _mStatName;

	private static MethodInfo _mStatId;

	private static MethodInfo _mStatInst;

	private static MethodInfo _mStatSide;

	private static MethodInfo _mStatBoss;

	private static MethodInfo _mStatLevel;

	private static MethodInfo _mIdUnique;

	private static MethodInfo _tryCastCS;

	private static MethodInfo _tryCastDBS;

	private static readonly Dictionary<Type, MethodInfo> _nameGetters = new System.Collections.Generic.Dictionary<Type, MethodInfo>();

	private static MethodInfo _mStatModel;

	private static MethodInfo _mModelAssetId;

	private static readonly Dictionary<string, string> _ownerAssets = new System.Collections.Generic.Dictionary<string, string>();

	private static readonly Dictionary<string, Texture2D> _iconTex = new System.Collections.Generic.Dictionary<string, Texture2D>();

	private static int _iconCopyLogs;

	private static long _diagHits;

	private static readonly Dictionary<string, Bucket> _buckets = new System.Collections.Generic.Dictionary<string, Bucket>();

	private static readonly Dictionary<int, long> _attackContinuousByUnit = new System.Collections.Generic.Dictionary<int, long>();

	private static readonly Dictionary<int, string> _ownerNameByUnit = new System.Collections.Generic.Dictionary<int, string>();

	private static long _totalHits;

	private static long _skippedNonEnemy;

	private static long _unresolvedTarget;

	private static DateTime _startedAt = DateTime.Now;

	private static readonly Dictionary<string, long> _unresolvedCensus = new System.Collections.Generic.Dictionary<string, long>();

	private static long _censusRuns;

	private const long CensusMax = 3000L;

	private static long _version;

	public static bool DumpEnabled => _dumpEnabled;

	public static long Version
	{
		get
		{
			lock (_lock)
			{
				return _version;
			}
		}
	}

	public static int BucketCount
	{
		get
		{
			lock (_lock)
			{
				return _buckets.Count;
			}
		}
	}

	public static int IconCount
	{
		get
		{
			lock (_lock)
			{
				return _iconTex.Count;
			}
		}
	}

	public static void Initialize()
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Expected Obj, but got Unknown
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_0263: Expected Obj, but got Unknown
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b6: Expected Obj, but got Unknown
		try
		{
			_dumpEnabled = false;
			_harmony = new Harmony("com.abysssniff.dpsprobe");
			_damageAttrType = FindType("Project.Ingame.DamageAttribute");
			_charStatusType = FindType("Project.Ingame.CharacterStatus");
			_disasterBossType = FindType("Project.Ingame.DisasterBoss.Components.DisasterBossStatus");
			Type type = FindType("Project.Ingame.UnitHpStatus");
			if (_damageAttrType == null || type == null)
			{
				ProbeLog($"init abort — DamageAttribute={_damageAttrType != null} UnitHpStatus={type != null}");
				return;
			}
			_mValue = AccessTools.Method(_damageAttrType, "get_Value", (Type[])null, (Type[])null);
			_mOwner = AccessTools.Method(_damageAttrType, "get_Owner", (Type[])null, (Type[])null);
			_mExec = AccessTools.Method(_damageAttrType, "get_Exec", (Type[])null, (Type[])null);
			_mTarget = AccessTools.Method(_damageAttrType, "get_Target", (Type[])null, (Type[])null);
			_mActionSrc = AccessTools.Method(_damageAttrType, "get_ActionSourceInfo", (Type[])null, (Type[])null);
			_mSkillType = AccessTools.Method(_damageAttrType, "get_SkillType", (Type[])null, (Type[])null);
			_mIsCont = AccessTools.Method(_damageAttrType, "get_IsContinuation", (Type[])null, (Type[])null);
			_mIsCrit = AccessTools.Method(_damageAttrType, "get_IsCritical", (Type[])null, (Type[])null);
			if (_charStatusType != null)
			{
				_mStatName = AccessTools.Method(_charStatusType, "get_Name", (Type[])null, (Type[])null);
				_mStatId = AccessTools.Method(_charStatusType, "get_Identifier", (Type[])null, (Type[])null);
				_mStatInst = AccessTools.Method(_charStatusType, "get_InstanceType", (Type[])null, (Type[])null);
				_mStatSide = AccessTools.Method(_charStatusType, "get_Side", (Type[])null, (Type[])null);
				_mStatBoss = AccessTools.Method(_charStatusType, "get_IsBoss", (Type[])null, (Type[])null);
				_mStatLevel = AccessTools.Method(_charStatusType, "get_Level", (Type[])null, (Type[])null);
			}
			MethodInfo methodInfo = AccessTools.GetDeclaredMethods(type).FirstOrDefault((MethodInfo x) => x.Name == "Damage" && x.GetParameters().Length == 1);
			if (methodInfo == null)
			{
				ProbeLog("UnitHpStatus.Damage NOT FOUND");
				return;
			}
			_harmony.Patch((MethodBase)methodInfo, (HarmonyMethod)null, new HarmonyMethod(typeof(DpsProbePatch), "Post_Damage", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			Type type2 = FindType("Project.CharacterAssetService");
			MethodInfo methodInfo2 = ((type2 != null) ? AccessTools.Method(type2, "GetCharacterIconCache", (Type[])null, (Type[])null) : null);
			if (methodInfo2 != null)
			{
				_harmony.Patch((MethodBase)methodInfo2, (HarmonyMethod)null, new HarmonyMethod(typeof(DpsProbePatch), "Post_GetIconCache", (Type[])null), (HarmonyMethod)null, (HarmonyMethod)null, (HarmonyMethod)null);
			}
			else
			{
				ProbeLog("GetCharacterIconCache NOT FOUND — overlay 將以文字名顯示");
			}
			ProbeLog("=== DpsProbe installed — hook UnitHpStatus.Damage. 新關卡自動歸零（F5 手動備援）；F10 dump 預設 OFF ===");
		}
		catch (Exception ex)
		{
			ProbeLog("Initialize fail: " + ex);
		}
	}

	public static void Post_Damage(object __instance, object[] __args)
	{
		if (!Enabled)
		{
			return;
		}
		long t = HookProfiler.T0();
		try
		{
			if (__args == null || __args.Length == 0 || __args[0] == null || _mValue == null)
			{
				return;
			}
			object obj = __args[0];
			int num = SafeInt(_mValue, obj);
			if (num <= 0)
			{
				return;
			}
			_totalHits++;
			bool flag = _diagHits < 5;
			if (flag)
			{
				_diagHits++;
				ProbeLog($"bc#{_diagHits} A:hit value={num}");
			}
			object obj2 = ResolveStatus(_mTarget, obj, out var isDisasterBoss);
			if (obj2 == null)
			{
				_unresolvedTarget++;
				CensusUnresolved(_mTarget, obj);
				return;
			}
			bool flag2;
			bool flag3;
			if (isDisasterBoss)
			{
				flag2 = true;
				flag3 = true;
			}
			else
			{
				flag3 = SafeEnum(_mStatSide, obj2) == 1;
				flag2 = SafeBool(_mStatBoss, obj2);
			}
			if (!flag3 && !flag2)
			{
				_skippedNonEnemy++;
				return;
			}
			if (flag)
			{
				ProbeLog($"bc B:target ok boss={flag2}");
			}
			string text = "?";
			object obj3 = ((_mActionSrc != null) ? _mActionSrc.Invoke(obj, null) : null);
			if (obj3 != null)
			{
				if (_mSourceType == null)
				{
					_mSourceType = AccessTools.Method(obj3.GetType(), "get_SourceType", (Type[])null, (Type[])null);
				}
				if (_mSourceType != null)
				{
					text = SafeStr(_mSourceType, obj3);
				}
			}
			string text2 = SafeStr(_mSkillType, obj);
			bool flag4 = SafeBool(_mIsCont, obj);
			bool flag5 = SafeBool(_mIsCrit, obj);
			object obj4 = ResolveStatus(_mOwner, obj, out var isDisasterBoss2);
			object obj5 = ResolveStatus(_mExec, obj, out var _);
			string text3 = "(無)";
			int num2 = -1;
			bool flag6 = false;
			if (obj4 != null && !isDisasterBoss2)
			{
				text3 = StatNameAny(obj4);
				num2 = ResolveUniqueId(obj4);
				flag6 = SafeEnum(_mStatSide, obj4) == 0;
				if (flag6)
				{
					EnsureOwnerAsset(text3, obj4);
				}
			}
			if (flag)
			{
				ProbeLog("bc C:owner/exec ok");
			}
			bool flag7 = obj5 != null && SafeEnum(_mStatInst, obj5) == 1;
			string text4 = "";
			if (!flag6)
			{
				text3 = "(無)";
				num2 = -1;
				text4 = ((obj5 != null) ? StatNameAny(obj5) : "(未解析)");
			}
			else
			{
				bool directAction = !flag7 && text == "Character";
				//AttackContinuousProbePatch.ObservePlayerDamage(num2, text3, text2, num, directAction);
			}
			string key = $"{text}|{text2}|sum{(flag7 ? 1 : 0)}|boss{(flag2 ? 1 : 0)}|cont{(flag4 ? 1 : 0)}|{num2}|{text3}|{text4}";
			lock (_lock)
			{
				if (!_buckets.TryGetValue(key, out var value))
				{
					value = new Bucket
					{
						SourceType = text,
						Skill = text2,
						IsSummon = flag7,
						ToBoss = flag2,
						IsCont = flag4,
						OwnerName = text3,
						OwnerId = num2,
						ExecTag = text4
					};
					_buckets[key] = value;
				}
				value.Sum += num;
				value.Count++;
				if (flag5)
				{
					value.Crit++;
				}
				_version++;
			}
			if (flag)
			{
				ProbeLog("bc D:bucketed");
			}
		}
		catch (Exception ex)
		{
			try
			{
				ProbeLog("Post_Damage err: " + ex.Message);
			}
			catch
			{
			}
		}
		finally
		{
			HookProfiler.Add(HookProfiler.P.DpsDamage, t);
		}
	}

	private static CharaBreakdown ClassifyCharaBucket(Bucket b)
	{
		if (b.Skill == "ActionNormal")
		{
			return CharaBreakdown.Normal;
		}
		if (b.Skill == "ActionSkill")
		{
			return CharaBreakdown.Skill;
		}
		if (b.Skill == "ChainSkill")
		{
			return CharaBreakdown.Chain;
		}
		if (b.Skill == "SpecialSkill")
		{
			return CharaBreakdown.Special;
		}
		if (b.OwnerName == "リエラ" && b.SourceType == "Character" && b.Skill == "None" && !b.IsCont)
		{
			return CharaBreakdown.Skill;
		}
		if (b.IsCont)
		{
			return CharaBreakdown.Continuation;
		}
		return CharaBreakdown.Other;
	}

	public static Snapshot GetSnapshot()
	{
		lock (_lock)
		{
			Snapshot snapshot = new Snapshot
			{
				Hits = _totalHits
			};
			foreach (IGrouping<string, Bucket> g in from b in _buckets.Values
				where b.OwnerId >= 0
				group b by b.OwnerName)
			{
				CharRow charRow = new CharRow
				{
					Name = g.Key,
					AssetId = (_ownerAssets.TryGetValue(g.Key, out var value) ? value : null)
				};
				foreach (Bucket item in g)
				{
					charRow.Total += item.Sum;
					if (item.ToBoss)
					{
						charRow.Boss += item.Sum;
					}
					if (item.IsSummon)
					{
						charRow.Summon += item.Sum;
						continue;
					}
					if (item.SourceType == "Ability")
					{
						charRow.Pursuit += item.Sum;
						continue;
					}
					charRow.Chara += item.Sum;
					switch (ClassifyCharaBucket(item))
					{
					case CharaBreakdown.Normal:
						charRow.Normal += item.Sum;
						break;
					case CharaBreakdown.Skill:
						charRow.SkillD += item.Sum;
						break;
					case CharaBreakdown.Chain:
						charRow.Chain += item.Sum;
						break;
					case CharaBreakdown.Special:
						charRow.Special += item.Sum;
						break;
					case CharaBreakdown.Continuation:
						charRow.Continuation += item.Sum;
						break;
					default:
						charRow.Other += item.Sum;
						break;
					}
				}
				charRow.AttackContinuous = _attackContinuousByUnit.Where((KeyValuePair<int, long> kv) => _ownerNameByUnit.TryGetValue(kv.Key, out var value2) && value2 == g.Key).Sum((KeyValuePair<int, long> kv) => kv.Value);
				snapshot.Chars.Add(charRow);
			}
			snapshot.Chars.Sort((CharRow a, CharRow b) => b.Total.CompareTo(a.Total));
			foreach (Bucket item2 in _buckets.Values.Where((Bucket b) => b.OwnerId < 0))
			{
				if (item2.SourceType == "ManaGem")
				{
					snapshot.Mana += item2.Sum;
					if (item2.ToBoss)
					{
						snapshot.ManaBoss += item2.Sum;
					}
				}
				else
				{
					snapshot.Other += item2.Sum;
					if (item2.ToBoss)
					{
						snapshot.OtherBoss += item2.Sum;
					}
				}
			}
			foreach (CharRow @char in snapshot.Chars)
			{
				snapshot.TeamTotal += @char.Total;
			}
			snapshot.TeamTotal += snapshot.Mana + snapshot.Other;
			return snapshot;
		}
	}

	public static bool SetEnabled(bool on, string source)
	{
		if (Enabled == on)
		{
			return Enabled;
		}
		Enabled = on;
		long value;
		lock (_lock)
		{
			value = _buckets.Count;
		}
		try
		{
			Plugin.WarnBoth($"[DpsProbe] DPS 統計 + overlay {(on ? "ON" : "OFF")}（{source}）" + (on ? "" : $" — hook 短路，累計資料保留（{value} 桶，F5 可歸零）"));
		}
		catch
		{
		}
		return Enabled;
	}

	public static bool ToggleEnabled()
	{
		return SetEnabled(!Enabled, "F12");
	}

	public static void RecordAttackContinuous(int unitId, string ownerName)
	{
		if (!Enabled || unitId < 0 || string.IsNullOrEmpty(ownerName))
		{
			return;
		}
		lock (_lock)
		{
			_ownerNameByUnit[unitId] = ownerName;
			_attackContinuousByUnit.TryGetValue(unitId, out var value);
			_attackContinuousByUnit[unitId] = value + 1;
			_version++;
		}
	}

	public static bool ToggleDump()
	{
		if (!_dumpEnabled)
		{
			_dumpEnabled = true;
			Dump("F10 ON (immediate snapshot)");
			try
			{
				Plugin.WarnBoth("[DpsDump] ON — snapshot saved to " + LogPath + "; press F10 again to save and turn OFF.");
			}
			catch
			{
			}
			return true;
		}
		Dump("F10 OFF (final snapshot)");
		_dumpEnabled = false;
		try
		{
			Plugin.WarnBoth("[DpsDump] OFF — final snapshot saved to " + LogPath + ".");
		}
		catch
		{
		}
		return false;
	}

	public static void Dump(string reason)
	{
		if (!Plugin.FileLogEnabled)
		{
			return;
		}
		try
		{
			string contents;
			lock (_lock)
			{
				StringBuilder stringBuilder = new StringBuilder();
				double value = Math.Max(0.001, (DateTime.Now - _startedAt).TotalSeconds);
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder3 = stringBuilder2;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(100, 6, stringBuilder2);
				handler.AppendLiteral("===================== DPS DUMP ");
				handler.AppendFormatted(DateTime.Now, "yyyy-MM-dd HH:mm:ss.fff");
				handler.AppendLiteral(" reason=");
				handler.AppendFormatted(reason);
				handler.AppendLiteral(" t+");
				handler.AppendFormatted(value, "0.0");
				handler.AppendLiteral("s hits=");
				handler.AppendFormatted(_totalHits);
				handler.AppendLiteral(" skipNonEnemy=");
				handler.AppendFormatted(_skippedNonEnemy);
				handler.AppendLiteral(" unresolvedTgt=");
				handler.AppendFormatted(_unresolvedTarget);
				handler.AppendLiteral(" =====================");
				stringBuilder3.AppendLine(ref handler);
				stringBuilder.AppendLine("-- raw buckets (SourceType/Skill | summon | boss | continuation | owner/id | exec) --");
				foreach (Bucket item in _buckets.Values.OrderByDescending((Bucket x) => x.Sum))
				{
					stringBuilder2 = stringBuilder;
					StringBuilder stringBuilder4 = stringBuilder2;
					handler = new StringBuilder.AppendInterpolatedStringHandler(61, 11, stringBuilder2);
					handler.AppendLiteral("   ");
					handler.AppendFormatted<string>(item.SourceType, -12);
					handler.AppendLiteral("/");
					handler.AppendFormatted<string>(item.Skill, -12);
					handler.AppendLiteral(" summon=");
					handler.AppendFormatted(item.IsSummon ? 1 : 0);
					handler.AppendLiteral(" boss=");
					handler.AppendFormatted(item.ToBoss ? 1 : 0);
					handler.AppendLiteral(" cont=");
					handler.AppendFormatted(item.IsCont ? 1 : 0);
					handler.AppendLiteral(" owner=");
					handler.AppendFormatted(item.OwnerName);
					handler.AppendLiteral(" id=");
					handler.AppendFormatted(item.OwnerId);
					handler.AppendLiteral(" exec=");
					handler.AppendFormatted(item.ExecTag);
					handler.AppendLiteral(" damage=");
					handler.AppendFormatted(item.Sum, "n0");
					handler.AppendLiteral(" hits=");
					handler.AppendFormatted(item.Count);
					handler.AppendLiteral(" crit=");
					handler.AppendFormatted(item.Crit);
					stringBuilder4.AppendLine(ref handler);
				}
				stringBuilder.AppendLine("-- per-character rollup --");
				long num = 0L;
				long num2 = 0L;
				foreach (IGrouping<string, Bucket> item2 in from b in _buckets.Values
					where b.OwnerId >= 0
					group b by b.OwnerName into g
					orderby g.Sum((Bucket b) => b.Sum) descending
					select g)
				{
					long num3 = item2.Sum((Bucket b) => b.Sum);
					long num4 = item2.Where((Bucket b) => b.ToBoss).Sum((Bucket b) => b.Sum);
					long num5 = item2.Where((Bucket b) => b.IsSummon).Sum((Bucket b) => b.Sum);
					long num6 = item2.Where((Bucket b) => !b.IsSummon && b.SourceType == "Ability").Sum((Bucket b) => b.Sum);
					long num7 = num3 - num5 - num6;
					List<Bucket> source = item2.Where((Bucket b) => !b.IsSummon && b.SourceType != "Ability").ToList();
					long num8 = source.Where((Bucket b) => ClassifyCharaBucket(b) == CharaBreakdown.Normal).Sum((Bucket b) => b.Sum);
					long num9 = source.Where((Bucket b) => ClassifyCharaBucket(b) == CharaBreakdown.Skill).Sum((Bucket b) => b.Sum);
					long num10 = source.Where((Bucket b) => ClassifyCharaBucket(b) == CharaBreakdown.Chain).Sum((Bucket b) => b.Sum);
					long num11 = source.Where((Bucket b) => ClassifyCharaBucket(b) == CharaBreakdown.Special).Sum((Bucket b) => b.Sum);
					long num12 = source.Where((Bucket b) => ClassifyCharaBucket(b) == CharaBreakdown.Continuation).Sum((Bucket b) => b.Sum);
					long num13 = source.Where((Bucket b) => ClassifyCharaBucket(b) == CharaBreakdown.Other).Sum((Bucket b) => b.Sum);
					long value2 = num7 - num8 - num9 - num10 - num11 - num12 - num13;
					num += num3;
					num2 += num4;
					stringBuilder2 = stringBuilder;
					StringBuilder stringBuilder5 = stringBuilder2;
					handler = new StringBuilder.AppendInterpolatedStringHandler(110, 13, stringBuilder2);
					handler.AppendLiteral("   ");
					handler.AppendFormatted(item2.Key);
					handler.AppendLiteral(": total=");
					handler.AppendFormatted(num3, "n0");
					handler.AppendLiteral(" boss=");
					handler.AppendFormatted(num4, "n0");
					handler.AppendLiteral(" chara=");
					handler.AppendFormatted(num7, "n0");
					handler.AppendLiteral(" normal=");
					handler.AppendFormatted(num8, "n0");
					handler.AppendLiteral(" skill=");
					handler.AppendFormatted(num9, "n0");
					handler.AppendLiteral(" chain=");
					handler.AppendFormatted(num10, "n0");
					handler.AppendLiteral(" special=");
					handler.AppendFormatted(num11, "n0");
					handler.AppendLiteral(" continuation=");
					handler.AppendFormatted(num12, "n0");
					handler.AppendLiteral(" other=");
					handler.AppendFormatted(num13, "n0");
					handler.AppendLiteral(" BREAKDOWN_DELTA=");
					handler.AppendFormatted(value2, "n0");
					handler.AppendLiteral(" pursuit=");
					handler.AppendFormatted(num6, "n0");
					handler.AppendLiteral(" summon=");
					handler.AppendFormatted(num5, "n0");
					stringBuilder5.AppendLine(ref handler);
				}
				long num14 = _buckets.Values.Where((Bucket b) => b.OwnerId < 0 && b.SourceType == "ManaGem").Sum((Bucket b) => b.Sum);
				long num15 = _buckets.Values.Where((Bucket b) => b.OwnerId < 0 && b.SourceType == "ManaGem" && b.ToBoss).Sum((Bucket b) => b.Sum);
				long num16 = _buckets.Values.Where((Bucket b) => b.OwnerId < 0 && b.SourceType != "ManaGem").Sum((Bucket b) => b.Sum);
				long num17 = _buckets.Values.Where((Bucket b) => b.OwnerId < 0 && b.SourceType != "ManaGem" && b.ToBoss).Sum((Bucket b) => b.Sum);
				stringBuilder2 = stringBuilder;
				StringBuilder stringBuilder6 = stringBuilder2;
				handler = new StringBuilder.AppendInterpolatedStringHandler(65, 6, stringBuilder2);
				handler.AppendLiteral("-- global: Mana=");
				handler.AppendFormatted(num14, "n0");
				handler.AppendLiteral(" ManaBoss=");
				handler.AppendFormatted(num15, "n0");
				handler.AppendLiteral(" Other=");
				handler.AppendFormatted(num16, "n0");
				handler.AppendLiteral(" OtherBoss=");
				handler.AppendFormatted(num17, "n0");
				handler.AppendLiteral(" teamTotal=");
				handler.AppendFormatted(num + num14 + num16, "n0");
				handler.AppendLiteral(" teamBoss=");
				handler.AppendFormatted(num2 + num15 + num17, "n0");
				stringBuilder6.AppendLine(ref handler);
				if (_unresolvedCensus.Count > 0)
				{
					stringBuilder2 = stringBuilder;
					StringBuilder stringBuilder7 = stringBuilder2;
					handler = new StringBuilder.AppendInterpolatedStringHandler(43, 2, stringBuilder2);
					handler.AppendLiteral("-- unresolved target register census (");
					handler.AppendFormatted(_censusRuns);
					handler.AppendLiteral("/");
					handler.AppendFormatted(3000L);
					handler.AppendLiteral(") --");
					stringBuilder7.AppendLine(ref handler);
					foreach (KeyValuePair<string, long> item3 in _unresolvedCensus.OrderByDescending((KeyValuePair<string, long> k) => k.Value).Take(12))
					{
						stringBuilder2 = stringBuilder;
						StringBuilder stringBuilder8 = stringBuilder2;
						handler = new StringBuilder.AppendInterpolatedStringHandler(5, 2, stringBuilder2);
						handler.AppendLiteral("   x");
						handler.AppendFormatted(item3.Value);
						handler.AppendLiteral(" ");
						handler.AppendFormatted(item3.Key);
						stringBuilder8.AppendLine(ref handler);
					}
				}
				stringBuilder.AppendLine("==========================================================================================");
				contents = stringBuilder.ToString();
			}
			Directory.CreateDirectory(Path.GetDirectoryName(LogPath));
			File.AppendAllText(LogPath, contents);
			try
			{
				Plugin.WarnBoth("[DpsDump] wrote snapshot → " + LogPath);
			}
			catch
			{
			}
		}
		catch (Exception ex)
		{
			try
			{
				Plugin.ErrorBoth("[DpsDump] failed: " + ex);
			}
			catch
			{
			}
		}
	}

	public static void Reset(string source = null)
	{
		bool flag;
		lock (_lock)
		{
			flag = _dumpEnabled && _buckets.Count > 0;
		}
		if (flag)
		{
			Dump("AUTO before reset" + (string.IsNullOrEmpty(source) ? "" : (" source=" + source)));
		}
		lock (_lock)
		{
			_buckets.Clear();
			_attackContinuousByUnit.Clear();
			_ownerNameByUnit.Clear();
			_unresolvedCensus.Clear();
			_censusRuns = 0L;
			_totalHits = (_skippedNonEnemy = (_unresolvedTarget = 0L));
			_startedAt = DateTime.Now;
			_version++;
		}
		ProbeLog("--- RESET（歸零，重新統計）" + (string.IsNullOrEmpty(source) ? "" : (" source=" + source)) + " ---");
	}

	public static void Post_GetIconCache(object __instance, object[] __args, object __result)
	{
		if (!Enabled)
		{
			return;
		}
		long t = HookProfiler.T0();
		try
		{
			if (__args == null || __args.Length == 0 || !(__args[0] is string text) || string.IsNullOrEmpty(text) || __result == null)
			{
				return;
			}
			lock (_lock)
			{
				if (_iconTex.ContainsKey(text))
				{
					return;
				}
			}
			Sprite val = (Sprite)((__result is Sprite) ? __result : null);
			if ((UnityEngine.Object)(object)val == (UnityEngine.Object)null)
			{
				return;
			}
			Texture2D val2 = CopySpriteToTexture(val);
			if (!((UnityEngine.Object)(object)val2 == (UnityEngine.Object)null))
			{
				lock (_lock)
				{
					_iconTex[text] = val2;
				}
				if (_iconCopyLogs < 3)
				{
					_iconCopyLogs++;
					ProbeLog($"icon copied {text} {((Texture)val2).width}x{((Texture)val2).height}");
				}
			}
		}
		catch (Exception ex)
		{
			try
			{
				ProbeLog("Post_GetIconCache err: " + ex.Message);
			}
			catch
			{
			}
		}
		finally
		{
			HookProfiler.Add(HookProfiler.P.DpsIcon, t);
		}
	}

	public static Texture2D GetIconTexture(string assetId)
	{
		if (string.IsNullOrEmpty(assetId))
		{
			return null;
		}
		lock (_lock)
		{
			Texture2D value;
			return _iconTex.TryGetValue(assetId, out value) ? value : null;
		}
	}

	private static Texture2D CopySpriteToTexture(Sprite sp)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Expected Obj, but got Unknown
		RenderTexture val = null;
		RenderTexture active = RenderTexture.active;
		try
		{
			Texture2D texture = sp.texture;
			if ((UnityEngine.Object)(object)texture == (UnityEngine.Object)null)
			{
				return null;
			}
			Rect textureRect = sp.textureRect;
			val = RenderTexture.GetTemporary(((Texture)texture).width, ((Texture)texture).height, 0, (RenderTextureFormat)0);
			Graphics.Blit((Texture)(object)texture, val);
			RenderTexture.active = val;
			Texture2D val2 = new Texture2D((int)textureRect.width, (int)textureRect.height, (TextureFormat)4, false);
			val2.ReadPixels(new Rect(textureRect.x, textureRect.y, textureRect.width, textureRect.height), 0, 0);
			val2.Apply();
			((UnityEngine.Object)val2).hideFlags = (HideFlags)61;
			return val2;
		}
		catch
		{
			return null;
		}
		finally
		{
			try
			{
				RenderTexture.active = active;
				if ((UnityEngine.Object)(object)val != (UnityEngine.Object)null)
				{
					RenderTexture.ReleaseTemporary(val);
				}
			}
			catch
			{
			}
		}
	}

	private static void EnsureOwnerAsset(string name, object stat)
	{
		try
		{
			lock (_lock)
			{
				if (_ownerAssets.ContainsKey(name))
				{
					return;
				}
			}
			if (_mStatModel == null)
			{
				_mStatModel = AccessTools.Method(_charStatusType, "get_Model", (Type[])null, (Type[])null);
			}
			object obj = _mStatModel?.Invoke(stat, null);
			if (obj == null)
			{
				return;
			}
			if (_mModelAssetId == null)
			{
				_mModelAssetId = AccessTools.Method(obj.GetType(), "get_AssetId", (Type[])null, (Type[])null);
			}
			string value = _mModelAssetId?.Invoke(obj, null)?.ToString();
			if (string.IsNullOrEmpty(value))
			{
				return;
			}
			lock (_lock)
			{
				_ownerAssets[name] = value;
			}
		}
		catch
		{
		}
	}

	private static object ResolveStatus(MethodInfo attrGetter, object attr, out bool isDisasterBoss)
	{
		isDisasterBoss = false;
		try
		{
			if (attrGetter == null)
			{
				return null;
			}
			return RegisterGetStatus(attrGetter.Invoke(attr, null), out isDisasterBoss);
		}
		catch
		{
			return null;
		}
	}

	private static object RegisterGetStatus(object register, out bool isDisasterBoss)
	{
		isDisasterBoss = false;
		try
		{
			if (register == null || _charStatusType == null)
			{
				return null;
			}
			MethodInfo methodInfo = AccessTools.Method(register.GetType(), "get_Components", (Type[])null, (Type[])null);
			if (methodInfo == null)
			{
				return null;
			}
			object obj = methodInfo.Invoke(register, null);
			if (obj == null)
			{
				return null;
			}
			Type type = obj.GetType();
			MethodInfo methodInfo2 = AccessTools.Method(type, "get_Count", (Type[])null, (Type[])null);
			MethodInfo methodInfo3 = AccessTools.Method(type, "get_Item", (Type[])null, (Type[])null);
			if (methodInfo2 == null || methodInfo3 == null)
			{
				return null;
			}
			int num = (int)methodInfo2.Invoke(obj, null);
			object obj2 = null;
			for (int i = 0; i < num; i++)
			{
				object c = methodInfo3.Invoke(obj, new object[1] { i });
				object obj3 = TryCastStatus(c);
				if (obj3 != null)
				{
					return obj3;
				}
				if (obj2 == null)
				{
					obj2 = TryCastDBoss(c);
				}
			}
			if (obj2 != null)
			{
				isDisasterBoss = true;
				return obj2;
			}
			return null;
		}
		catch
		{
			return null;
		}
	}

	private static object TryCastDBoss(object c)
	{
		try
		{
			if (c == null || _disasterBossType == null)
			{
				return null;
			}
			if (_tryCastDBS == null)
			{
				MethodInfo methodInfo = c.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault((MethodInfo m) => m.Name == "TryCast" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
				if (methodInfo == null)
				{
					return null;
				}
				_tryCastDBS = methodInfo.MakeGenericMethod(_disasterBossType);
			}
			return _tryCastDBS.Invoke(c, null);
		}
		catch
		{
			return null;
		}
	}

	private static string StatNameAny(object stat)
	{
		if (stat == null)
		{
			return "?";
		}
		try
		{
			Type type = stat.GetType();
			if (!_nameGetters.TryGetValue(type, out var value))
			{
				value = AccessTools.Method(type, "get_Name", (Type[])null, (Type[])null);
				_nameGetters[type] = value;
			}
			return value?.Invoke(stat, null)?.ToString() ?? "?";
		}
		catch
		{
			return "?";
		}
	}

	private static void CensusUnresolved(MethodInfo attrGetter, object attr)
	{
		if (_censusRuns >= 3000)
		{
			return;
		}
		_censusRuns++;
		try
		{
			string key = DescribeRegister(attrGetter?.Invoke(attr, null));
			lock (_lock)
			{
				_unresolvedCensus.TryGetValue(key, out var value);
				_unresolvedCensus[key] = value + 1;
			}
		}
		catch
		{
		}
	}

	private static string DescribeRegister(object register)
	{
		try
		{
			if (register == null)
			{
				return "register=null";
			}
			MethodInfo methodInfo = AccessTools.Method(register.GetType(), "get_Components", (Type[])null, (Type[])null);
			if (methodInfo == null)
			{
				return register.GetType().Name + "(無Components)";
			}
			object obj = methodInfo.Invoke(register, null);
			if (obj == null)
			{
				return "components=null";
			}
			Type type = obj.GetType();
			int num = (int)AccessTools.Method(type, "get_Count", (Type[])null, (Type[])null).Invoke(obj, null);
			MethodInfo methodInfo2 = AccessTools.Method(type, "get_Item", (Type[])null, (Type[])null);
			List<string> list = new System.Collections.Generic.List<string>();
			for (int i = 0; i < num && i < 8; i++)
			{
				list.Add(Il2CppTypeName(methodInfo2.Invoke(obj, new object[1] { i })));
			}
			return string.Join(",", list);
		}
		catch (Exception ex)
		{
			return "err:" + ex.Message;
		}
	}

	private static string Il2CppTypeName(object c)
	{
		if (c == null)
		{
			return "null";
		}
		try
		{
			MethodInfo methodInfo = AccessTools.Method(c.GetType(), "GetIl2CppType", (Type[])null, (Type[])null);
			if (methodInfo != null)
			{
				object obj = methodInfo.Invoke(c, null);
				if (obj != null)
				{
					string text = AccessTools.Method(obj.GetType(), "get_Name", (Type[])null, (Type[])null)?.Invoke(obj, null)?.ToString();
					if (!string.IsNullOrEmpty(text))
					{
						return text;
					}
				}
			}
		}
		catch
		{
		}
		return c.GetType().Name;
	}

	private static object TryCastStatus(object c)
	{
		try
		{
			if (c == null || _charStatusType == null)
			{
				return null;
			}
			if (_tryCastCS == null)
			{
				MethodInfo methodInfo = c.GetType().GetMethods(BindingFlags.Instance | BindingFlags.Public).FirstOrDefault((MethodInfo m) => m.Name == "TryCast" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0);
				if (methodInfo == null)
				{
					return null;
				}
				_tryCastCS = methodInfo.MakeGenericMethod(_charStatusType);
			}
			return _tryCastCS.Invoke(c, null);
		}
		catch
		{
			return null;
		}
	}

	private static int ResolveUniqueId(object stat)
	{
		try
		{
			if (_mStatId == null)
			{
				return -1;
			}
			object obj = _mStatId.Invoke(stat, null);
			if (obj == null)
			{
				return -1;
			}
			if (_mIdUnique == null)
			{
				_mIdUnique = AccessTools.Method(obj.GetType(), "get_UniqueId", (Type[])null, (Type[])null);
			}
			if (_mIdUnique == null)
			{
				return -1;
			}
			return (int)_mIdUnique.Invoke(obj, null);
		}
		catch
		{
			return -1;
		}
	}

	private static int SafeInt(MethodInfo m, object o)
	{
		try
		{
			return (int)m.Invoke(o, null);
		}
		catch
		{
			return -1;
		}
	}

	private static bool SafeBool(MethodInfo m, object o)
	{
		try
		{
			return m != null && (bool)m.Invoke(o, null);
		}
		catch
		{
			return false;
		}
	}

	private static string SafeStr(MethodInfo m, object o)
	{
		try
		{
			return m?.Invoke(o, null)?.ToString() ?? "?";
		}
		catch
		{
			return "?";
		}
	}

	private static int SafeEnum(MethodInfo m, object o)
	{
		try
		{
			object obj = m?.Invoke(o, null);
			return (obj == null) ? (-1) : Convert.ToInt32(obj, CultureInfo.InvariantCulture);
		}
		catch
		{
			try
			{
				object obj3 = m?.Invoke(o, null);
				return (obj3?.ToString() == "Enemy" || obj3?.ToString() == "SummonUnit") ? 1 : 0;
			}
			catch
			{
				return -1;
			}
		}
	}

	private static Type FindType(string fullName)
	{
		Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
		for (int i = 0; i < assemblies.Length; i++)
		{
			Type type = assemblies[i].GetType(fullName);
			if (type != null)
			{
				return type;
			}
		}
		return null;
	}

	private static void ProbeLog(string label)
	{
		if (Plugin.FileLogEnabled)
		{
			try
			{
				lock (_lock)
				{
					File.AppendAllText(LogPath, $"[{DateTime.Now:HH:mm:ss.fff}] {label}{Environment.NewLine}");
				}
			}
			catch
			{
			}
		}
		try
		{
			Plugin.Log.LogWarning((object)("[DpsProbe] " + label));
		}
		catch
		{
		}
	}
}
