using UnityEngine;

namespace AbyssSniff.Patches;

public static class DpsOverlay
{
	public enum SortKey
	{
		Total,
		Boss
	}

	public static bool Visible = true;

	private static SortKey _sort = SortKey.Total;

	private static DpsProbePatch.Snapshot _snap;

	private static long _lastVersion = -1L;

	private static float _lastRefresh;

	private static Texture2D _tex;

	private static GUIStyle _stName;

	private static GUIStyle _stLabel;

	private static GUIStyle _stNum;

	private static GUIStyle _stHeader;

	private static bool _stylesReady;

	private static readonly Color ColTotal = new Color(0.95f, 0.63f, 0.11f);

	private static readonly Color ColBoss = new Color(0.9f, 0.22f, 0.16f);

	private static readonly Color ColChar = new Color(0.2f, 0.55f, 0.95f);

	private static readonly Color ColPur = new Color(0.62f, 0.32f, 0.9f);

	private static readonly Color ColSum = new Color(0.3f, 0.85f, 0.35f);

	private static readonly Color ColNorm = new Color(0.55f, 0.75f, 0.95f);

	private static readonly Color ColSkill = new Color(0.25f, 0.45f, 0.9f);

	private static readonly Color ColChain = new Color(0.15f, 0.3f, 0.6f);

	private static readonly Color ColSpecial = new Color(0.55f, 0.35f, 0.9f);

	private static readonly Color ColContinuation = new Color(0.9f, 0.45f, 0.25f);

	private static readonly Color ColCharaOther = new Color(0.55f, 0.6f, 0.68f);

	private static readonly Color ColMana = new Color(0.25f, 0.8f, 0.9f);

	private static readonly Color ColManaB = new Color(0.15f, 0.45f, 0.85f);

	private static readonly Color ColOther = new Color(0.7f, 0.7f, 0.7f);

	private static readonly Color ColOthB = new Color(0.85f, 0.45f, 0.2f);

	private const float PanelX = 8f;

	private const float PanelY = 60f;

	private const float PanelW = 350f;

	private const float IconSize = 56f;

	private const float RowH = 16f;

	private const float PadY = 5f;

	private const float PadX = 6f;

	private const float GapY = 6f;

	private const float LabelW = 80f;

	private const float BarW = 118f;

	public static void Toggle()
	{
		Visible = !Visible;
		try
		{
			Plugin.WarnBoth("[DpsOverlay] " + (Visible ? "shown" : "hidden") + " (Shift+F12；統計仍在跑，要連統計一起停按 F12)");
		}
		catch
		{
		}
	}

	public static void SetSort(SortKey key)
	{
		_sort = key;
		_lastVersion = -1L;
		_lastRefresh = 0f;
		try
		{
			Plugin.WarnBoth("[DpsOverlay] sort by " + ((key == SortKey.Total) ? "总伤害 (F1)" : "对灾厄 (F2)"));
		}
		catch
		{
		}
	}

	public static void OnGUI()
	{
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0204: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_022a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0473: Unknown result type (might be due to invalid IL or missing references)
		//IL_0250: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_04db: Unknown result type (might be due to invalid IL or missing references)
		//IL_02aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0523: Unknown result type (might be due to invalid IL or missing references)
		//IL_0304: Unknown result type (might be due to invalid IL or missing references)
		//IL_0331: Unknown result type (might be due to invalid IL or missing references)
		//IL_035e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0384: Unknown result type (might be due to invalid IL or missing references)
		//IL_03aa: Unknown result type (might be due to invalid IL or missing references)
		if (!Visible || !DpsProbePatch.Enabled)
		{
			return;
		}
		long t = HookProfiler.T0();
		try
		{
			Refresh();
			DpsProbePatch.Snapshot snap = _snap;
			if (snap == null || snap.Hits == 0L || (snap.Chars.Count == 0 && snap.Mana == 0L && snap.Other == 0L))
			{
				return;
			}
			EnsureStyles();
			long num = 1L;
			foreach (DpsProbePatch.CharRow @char in snap.Chars)
			{
				if (@char.Total > num)
				{
					num = @char.Total;
				}
			}
			if (snap.Mana > num)
			{
				num = snap.Mana;
			}
			if (snap.Other > num)
			{
				num = snap.Other;
			}
			float num2 = 60f;
			foreach (DpsProbePatch.CharRow char2 in snap.Chars)
			{
				float num3 = (float)(2 + ((char2.Boss > 0) ? 1 : 0) + ((char2.Chara > 0) ? 1 : 0) + ((char2.Pursuit > 0) ? 1 : 0) + ((char2.Summon > 0) ? 1 : 0) + ((char2.Normal > 0) ? 1 : 0) + ((char2.SkillD > 0) ? 1 : 0) + ((char2.Chain > 0) ? 1 : 0) + ((char2.Special > 0) ? 1 : 0) + ((char2.Continuation > 0) ? 1 : 0) + ((char2.Other > 0) ? 1 : 0)) * 16f;
				float num4 = Mathf.Max(56f, num3) + 10f;
				DrawPanelBg(8f, num2, 350f, num4);
				Rect val = new Rect(14f, num2 + 5f, 56f, 56f);
				if (!DrawIcon(char2, val))
				{
					GUI.Label(val, char2.Name, _stName);
				}
				float x = 78f;
				float y = num2 + 5f + Mathf.Max(0f, (Mathf.Max(56f, num3) - num3) / 2f);
				DrawRow(x, ref y, "总伤害", char2.Total, num, ColTotal);
				if (char2.Boss > 0)
				{
					DrawRow(x, ref y, "对灾厄", char2.Boss, num, ColBoss);
				}
				if (char2.Chara > 0)
				{
					DrawRow(x, ref y, "角色伤害", char2.Chara, num, ColChar);
				}
				if (char2.Normal > 0)
				{
					DrawSubRow(x, ref y, "└普攻", char2.Normal, char2.Total, num, ColNorm);
				}
				if (char2.SkillD > 0)
				{
					DrawSubRow(x, ref y, "└技能", char2.SkillD, char2.Total, num, ColSkill);
				}
				if (char2.Chain > 0)
				{
					DrawSubRow(x, ref y, "└チェイン", char2.Chain, char2.Total, num, ColChain);
				}
				if (char2.Special > 0)
				{
					DrawSubRow(x, ref y, "└特殊", char2.Special, char2.Total, num, ColSpecial);
				}
				if (char2.Continuation > 0)
				{
					DrawSubRow(x, ref y, "└持續", char2.Continuation, char2.Total, num, ColContinuation);
				}
				if (char2.Other > 0)
				{
					DrawSubRow(x, ref y, "└其他", char2.Other, char2.Total, num, ColCharaOther);
				}
				if (char2.Pursuit > 0)
				{
					DrawRow(x, ref y, "追击伤害", char2.Pursuit, num, ColPur);
				}
				if (char2.Summon > 0)
				{
					DrawRow(x, ref y, "召唤物伤害", char2.Summon, num, ColSum);
				}
				DrawCountRow(x, ref y, "連擊次數", char2.AttackContinuous);
				num2 += num4 + 6f;
			}
			if (snap.Mana > 0 || snap.Other > 0)
			{
				int num5 = ((snap.Mana > 0) ? 1 : 0) + ((snap.ManaBoss > 0) ? 1 : 0) + ((snap.Other > 0) ? 1 : 0) + ((snap.OtherBoss > 0) ? 1 : 0);
				float h = 20f + (float)num5 * 16f + 10f;
				DrawPanelBg(8f, num2, 350f, h);
				GUI.Label(new Rect(14f, num2 + 5f, 338f, 20f), "其他伤害", _stHeader);
				float x2 = 14f;
				float y2 = num2 + 5f + 20f;
				if (snap.Mana > 0)
				{
					DrawRow(x2, ref y2, "Mana", snap.Mana, num, ColMana);
				}
				if (snap.ManaBoss > 0)
				{
					DrawRow(x2, ref y2, "Mana·灾厄", snap.ManaBoss, num, ColManaB);
				}
				if (snap.Other > 0)
				{
					DrawRow(x2, ref y2, "其他", snap.Other, num, ColOther);
				}
				if (snap.OtherBoss > 0)
				{
					DrawRow(x2, ref y2, "其他·灾厄", snap.OtherBoss, num, ColOthB);
				}
			}
		}
		catch
		{
		}
		finally
		{
			HookProfiler.Add(HookProfiler.P.OverlayGui, t);
		}
	}

	private static bool DrawIcon(DpsProbePatch.CharRow c, Rect r)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Texture2D iconTexture = DpsProbePatch.GetIconTexture(c.AssetId);
			if ((Object)(object)iconTexture == (Object)null)
			{
				return false;
			}
			GUI.DrawTexture(r, (Texture)(object)iconTexture);
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void DrawSubRow(float x, ref float y, string label, long value, long charTotal, long max, Color col)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		GUI.Label(new Rect(x + 12f, y, 68f, 16f), label, _stLabel);
		float num = x + 80f;
		GUI.color = new Color(0f, 0f, 0f, 0.6f);
		GUI.DrawTexture(new Rect(num, y + 3f, 118f, 9f), (Texture)(object)_tex);
		float num2 = ((max > 0) ? Mathf.Clamp01((float)value / (float)max) : 0f);
		if (num2 > 0f)
		{
			GUI.color = col;
			GUI.DrawTexture(new Rect(num, y + 3f, 118f * num2, 9f), (Texture)(object)_tex);
		}
		GUI.color = Color.white;
		double value2 = ((charTotal > 0) ? ((double)value * 100.0 / (double)charTotal) : 0.0);
		GUI.Label(new Rect(num + 118f + 4f, y, 350f - (num - 8f) - 118f - 12f, 16f), $"{value:n0} ({value2:0}%)", _stNum);
		y += 16f;
	}

	private static void DrawRow(float x, ref float y, string label, long value, long max, Color col)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		GUI.Label(new Rect(x, y, 80f, 16f), label, _stLabel);
		x += 80f;
		GUI.color = new Color(0f, 0f, 0f, 0.6f);
		GUI.DrawTexture(new Rect(x, y + 3f, 118f, 9f), (Texture)(object)_tex);
		float num = ((max > 0) ? Mathf.Clamp01((float)value / (float)max) : 0f);
		if (num > 0f)
		{
			GUI.color = col;
			GUI.DrawTexture(new Rect(x, y + 3f, 118f * num, 9f), (Texture)(object)_tex);
		}
		GUI.color = Color.white;
		GUI.Label(new Rect(x + 118f + 4f, y, 350f - (x - 8f) - 118f - 12f, 16f), value.ToString("n0"), _stNum);
		y += 16f;
	}

	private static void DrawCountRow(float x, ref float y, string label, long value)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		GUI.Label(new Rect(x, y, 198f, 16f), label, _stLabel);
		GUI.Label(new Rect(x + 80f + 118f + 4f, y, 350f - (x - 8f) - 80f - 118f - 12f, 16f), value.ToString("n0"), _stNum);
		y += 16f;
	}

	private static void DrawPanelBg(float x, float y, float w, float h)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		GUI.color = new Color(0f, 0f, 0f, 0.55f);
		GUI.DrawTexture(new Rect(x, y, w, h), (Texture)(object)_tex);
		GUI.color = Color.white;
	}

	private static void Refresh()
	{
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		if (realtimeSinceStartup - _lastRefresh < 0.33f && _snap != null)
		{
			return;
		}
		_lastRefresh = realtimeSinceStartup;
		long version = DpsProbePatch.Version;
		if (version == _lastVersion && _snap != null)
		{
			return;
		}
		_lastVersion = version;
		DpsProbePatch.Snapshot snapshot = DpsProbePatch.GetSnapshot();
		if (_sort == SortKey.Boss)
		{
			snapshot.Chars.Sort((DpsProbePatch.CharRow a, DpsProbePatch.CharRow b) => b.Boss.CompareTo(a.Boss));
		}
		_snap = snapshot;
	}

	private static void EnsureStyles()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Expected Obj, but got Unknown
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Expected Obj, but got Unknown
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Expected Obj, but got Unknown
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Expected Obj, but got Unknown
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Expected Obj, but got Unknown
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		if (!_stylesReady)
		{
			_tex = new Texture2D(1, 1, (TextureFormat)4, false);
			_tex.SetPixel(0, 0, Color.white);
			_tex.Apply();
			((Object)_tex).hideFlags = (HideFlags)61;
			_stName = new GUIStyle
			{
				fontSize = 11,
				fontStyle = (FontStyle)1,
				alignment = (TextAnchor)4,
				wordWrap = true
			};
			_stName.normal.textColor = Color.white;
			_stHeader = new GUIStyle
			{
				fontSize = 13,
				fontStyle = (FontStyle)1,
				alignment = (TextAnchor)3
			};
			_stHeader.normal.textColor = Color.white;
			_stLabel = new GUIStyle
			{
				fontSize = 12,
				alignment = (TextAnchor)3
			};
			_stLabel.normal.textColor = new Color(0.92f, 0.92f, 0.92f);
			_stNum = new GUIStyle
			{
				fontSize = 12,
				alignment = (TextAnchor)5
			};
			_stNum.normal.textColor = Color.white;
			_stylesReady = true;
		}
	}

	static DpsOverlay()
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0086: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
	}
}
