#nullable enable
using Godot;
using ProjectMenagerie.Core;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectMenagerie.Game;

// ModularBeanRig2D type - previously referenced from Liela.Visuals namespace
// Local implementation for the ProjectMenagerie Godot project
public enum BeanAttackVariant
{
	HeavyTackle,
	ArcaneBurst,
	QuickSlash,
	DefensiveBlock
}

// Battle animator interface used by ModularBeanRig2D
public class BeanBattleAnimator
{
	public void SetFaintedGhost(bool faded) { }

	public void PlayAttack(BeanAttackVariant variant, float direction)
	{
		// Play attack animation
	}
}

public partial class ModularBeanRig2D : Node2D
{
	// Sprite children for modular creature parts
	private Sprite2D? _bodySpr;
	private Sprite2D? _eyesSpr;
	private Sprite2D? _mawSpr;
	private Sprite2D? _crestSpr;
	private Sprite2D? _mantleSpr;
	private Sprite2D? _tailSpr;
	private readonly Sprite2D[] _legs = new Sprite2D[4];

	// Eye expression textures
	private readonly Dictionary<string, Texture2D> _eyeExprs = new(StringComparer.Ordinal);
	private readonly Dictionary<string, Texture2D> _mawExprs = new(StringComparer.Ordinal);

	public ModularBeanRig2D() { }

	public void LoadPartSet(BeanPartLoadout loadout)
	{
		if (string.IsNullOrEmpty(AssetRootPath)) return;

		// Load tail (Z=0, backmost)
		string tailDir = $"{AssetRootPath}/parts/{loadout.TailClass}/tail";
		string tailPath = $"{tailDir}/{loadout.TailClass}_tail_{loadout.TailIdx:D2}.png";
		var tailTex = LoadTexture(tailPath);
		if (tailTex != null)
		{
			_tailSpr = new Sprite2D { Texture = tailTex, Position = new Vector2(-18, -4), Name = "Tail" };
			AddChild(_tailSpr);
		}

		// Load mantle (back) - BackFar at Z=1, BackNear at Z=2 (behind Body)
		string mantleDir = $"{AssetRootPath}/parts/{loadout.MantleClass}/back_near";
		string mantlePath = $"{mantleDir}/{loadout.MantleClass}_back_{loadout.MantleIdx:D2}.png";
		var mantleTex = LoadTexture(mantlePath);
		if (mantleTex != null)
		{
			_mantleSpr = new Sprite2D { Texture = mantleTex, Position = new Vector2(-4, -10), Name = "Mantle" };
			AddChild(_mantleSpr);
		}

		// Load body (Z=5, in front of BackFar/BackNear)
		string bodyPath = $"{AssetRootPath}/bodies/body_{loadout.BodyType}.png";
		var bodyTex = LoadTexture(bodyPath);
		if (bodyTex != null)
		{
			_bodySpr = new Sprite2D { Texture = bodyTex, Position = Vector2.Zero, Name = "Body" };
			AddChild(_bodySpr);
		}

		// Load crest/ears/horns (Z=3=EarFar, Z=4=HornFar, Z=6=EarNear, Z=9=HornNear)
		string crestDir = $"{AssetRootPath}/parts/{loadout.CrestClass}/ear_near";
		string crestPath = $"{crestDir}/{loadout.CrestClass}_ear_{loadout.CrestIdx:D2}.png";
		var crestTex = LoadTexture(crestPath);
		if (crestTex != null)
		{
			_crestSpr = new Sprite2D { Texture = crestTex, Position = new Vector2(4, -18), Name = "Crest" };
			AddChild(_crestSpr);
		}

		// Load eyes with expressions (Z=7)
		string eyesDir = $"{AssetRootPath}/parts/{loadout.EyesClass}/eye";
		LoadEyeExpressions(eyesDir, loadout.EyesIdx);
		_eyesSpr = new Sprite2D { Position = new Vector2(10, -3), Name = "Eyes" };
		if (_eyeExprs.TryGetValue("ready", out Texture2D? eyeTex)) _eyesSpr.Texture = eyeTex;
		AddChild(_eyesSpr);

		// Load maw with expressions (Z=8)
		string mawDir = $"{AssetRootPath}/parts/{loadout.MawClass}/mouth";
		LoadMawExpressions(mawDir, loadout.MawIdx);
		_mawSpr = new Sprite2D { Position = new Vector2(12, 4), Name = "Maw" };
		if (_mawExprs.TryGetValue("ready", out Texture2D? mawTex)) _mawSpr.Texture = mawTex;
		AddChild(_mawSpr);

		// Load limbs (legs) - Z-order after other parts
		string limbsDir = $"{AssetRootPath}/parts/{loadout.LimbsClass}/ear_near";
		Vector2[] legOffsets = { new(-13, 12), new(-4, 14), new(8, 14), new(15, 11) };
		for (int i = 0; i < 4; i++)
		{
			string legPath = $"{limbsDir}/{loadout.LimbsClass}_ear_{loadout.LimbsIdx:D2}.png";
			var legTex = LoadTexture(legPath);
			if (legTex != null)
			{
				_legs[i] = new Sprite2D { Texture = legTex, Position = legOffsets[i], Name = $"Leg{i}" };
				AddChild(_legs[i]);
			}
		}
		ApplyShaders();
	}

	private static Shader? _washiShader;
	private static Shader? _eyeShader;
	private ShaderMaterial? _eyeMat;

	// Game class id (tide, ember, bloom, gale, stone, umbra) used to colorize body parts.
	public string PaletteClassId { get; set; } = "";

	// Per-part color ramps (keys: Body, Tail, Mantle, Crest, Leg). Overrides PaletteClassId.
	public Dictionary<string, (Color Shadow, Color Mid, Color Hi)> PartRamps { get; } = new();

	// Washi watercolor wash on body parts; living-eye shader on the eyes.
	private void ApplyShaders()
	{
		_washiShader ??= GD.Load<Shader>("res://Shaders/washi_watercolor.gdshader");
		_eyeShader ??= GD.Load<Shader>("res://Shaders/eye_alive_v6.gdshader");

		var washiTargets = new List<Sprite2D?> { _tailSpr, _mantleSpr, _bodySpr, _crestSpr };
		washiTargets.AddRange(_legs);
		foreach (var spr in washiTargets)
		{
			if (spr == null || _washiShader == null) continue;
			var mat = new ShaderMaterial { Shader = _washiShader };
			string key = spr.Name.ToString().StartsWith("Leg") ? "Leg" : spr.Name.ToString();
			if (PartRamps.TryGetValue(key, out var ramp))
			{
				mat.SetShaderParameter("ramp_shadow", ramp.Shadow);
				mat.SetShaderParameter("ramp_mid", ramp.Mid);
				mat.SetShaderParameter("ramp_hi", ramp.Hi);
				mat.SetShaderParameter("color_mix", 0.9f);
			}
			else if (!string.IsNullOrEmpty(PaletteClassId))
			{
				var lut = QuadrupedPartArt.GetLut(PaletteClassId);
				mat.SetShaderParameter("ramp_shadow", lut.Shadow);
				mat.SetShaderParameter("ramp_mid", lut.Mid);
				mat.SetShaderParameter("ramp_hi", lut.Hi);
				mat.SetShaderParameter("color_mix", 0.9f);
			}
			spr.Material = mat;
		}

		if (_eyesSpr != null && _eyeShader != null)
		{
			_eyeMat = new ShaderMaterial { Shader = _eyeShader };
			_eyesSpr.Material = _eyeMat;
		}
	}

	private void LoadEyeExpressions(string dir, int idx)
	{
		// Base eye art for the part; expression overrides come from anim/eye_expressions.
		string cls = dir.Split('/')[^2];
		var baseTex = LoadTexture($"{dir}/{cls}_eye_{idx:D2}.png");
		if (baseTex != null)
			foreach (string k in new[] { "idle", "ready", "attack", "cast", "blink" })
				_eyeExprs[k] = baseTex;

		string animDir = $"{AssetRootPath}/anim/eye_expressions";
		var angry = LoadTexture($"{animDir}/eye_angry_brows.png");
		var hurt = LoadTexture($"{animDir}/eye_hurt_x.png");
		var chomp = LoadTexture($"{animDir}/eye_chomp_squeezed.png");
		if (angry != null) { _eyeExprs["attack"] = angry; _eyeExprs["cast"] = angry; }
		if (hurt != null) _eyeExprs["hurt"] = hurt;
		if (chomp != null) _eyeExprs["chomp"] = chomp;
	}

	private void LoadMawExpressions(string dir, int idx)
	{
		string cls = dir.Split('/')[^2];
		var baseTex = LoadTexture($"{dir}/{cls}_mouth_{idx:D2}.png");
		if (baseTex != null)
			foreach (string k in new[] { "idle", "ready", "attack", "cast", "hurt" })
				_mawExprs[k] = baseTex;

		// Per-state mouth art currently exists for the dragon class only.
		string stateDir = $"{AssetRootPath}/anim/mouth_states";
		int n = Math.Clamp(idx, 1, 3);
		var map = new (string expr, string state)[] { ("idle", "idle"), ("ready", "happy"), ("attack", "battle"), ("cast", "battle"), ("hurt", "hurt") };
		foreach (var (expr, state) in map)
		{
			var tex = LoadTexture($"{stateDir}/{cls}_mouth_{state}_{n:D2}.png");
			if (tex != null) _mawExprs[expr] = tex;
		}
	}

	private Texture2D? LoadTexture(string path)
	{
		if (ResourceLoader.Exists(path))
			return GD.Load<Texture2D>(path);
		return null;
	}

	public Texture2D? GetEyeTexture(string expr) => _eyeExprs.TryGetValue(expr, out var t) ? t : null;
	public Texture2D? GetMawTexture(string expr) => _mawExprs.TryGetValue(expr, out var t) ? t : null;

	public void SetEyeExpression(string expr)
	{
		if (_eyesSpr != null && _eyeExprs.TryGetValue(expr, out var tex))
			_eyesSpr.Texture = tex;
	}

	public void SetMawExpression(string expr)
	{
		if (_mawSpr != null && _mawExprs.TryGetValue(expr, out var tex))
			_mawSpr.Texture = tex;
	}

	public string AssetRootPath { get; set; } = "";

	public BeanBattleAnimator BattleAnimator { get; } = new BeanBattleAnimator();

	// Animation state for V6 rig sprites
	private float _blinkTimer = 2.6f;
	private bool _reducedMotion;

	public void SetReducedMotion(bool reduced) => _reducedMotion = reduced;

	public void Animate(float dt, float t, bool alive, string animState)
	{
		if (_reducedMotion || !alive) return;

		float breath = Mathf.Sin(t * 3.8f) * 0.035f;
		if (_eyeMat != null)
		{
			float ph = t % 3.2f;
			_eyeMat.SetShaderParameter("blink", ph > 3.05f ? 1.0f : 0.0f);
			_eyeMat.SetShaderParameter("look", new Vector2(Mathf.Sin(t * 0.7f) * 1.5f, 0f));
		}

		// Tail wag
		if (_tailSpr != null)
			_tailSpr.RotationDegrees = Mathf.Sin(t * 5.2f) * 14f;

		// Crest bob
		if (_crestSpr != null)
			_crestSpr.RotationDegrees = Mathf.Sin(t * 3.6f) * 5f;

		// Mantle float
		if (_mantleSpr != null)
			_mantleSpr.Position = new Vector2(_mantleSpr.Position.X, -10f + Mathf.Sin(t * 3.8f) * 1.4f);

		// Leg stride
		if (animState == "attack")
		{
			for (int i = 0; i < 4; i++)
			{
				if (_legs[i] != null)
					_legs[i].RotationDegrees = Mathf.Sin(t * 14f + i * 1.6f) * 28f;
			}
		}
		else
		{
			for (int i = 0; i < 4; i++)
			{
				if (_legs[i] != null)
					_legs[i].RotationDegrees = 0f;
			}
		}

		// Blink
		_blinkTimer -= dt;
		if (_blinkTimer <= 0f && animState == "ready" && _eyesSpr != null)
		{
			if (_eyeExprs.TryGetValue("blink", out var blinkTex))
				_eyesSpr.Texture = blinkTex;
			if (_blinkTimer <= -0.14f)
			{
				if (_eyeExprs.TryGetValue("ready", out var readyTex))
					_eyesSpr.Texture = readyTex;
				_blinkTimer = 2.6f + (t % 1.8f);
			}
		}
	}

	public struct BeanPartLoadout
	{
		public string BodyType { get; }
		public string Arch { get; }
		public int Seed { get; }
		public string EyesClass { get; }
		public int EyesIdx { get; }
		public string MawClass { get; }
		public int MawIdx { get; }
		public string CrestClass { get; }
		public int CrestIdx { get; }
		public string LimbsClass { get; }
		public int LimbsIdx { get; }
		public string MantleClass { get; }
		public int MantleIdx { get; }
		public string TailClass { get; }
		public int TailIdx { get; }

		public BeanPartLoadout(
			string bodyType, string arch, int seed,
			string eyesClass, int eyesIdx,
			string mawClass, int mawIdx,
			string crestClass, int crestIdx,
			string limbsClass, int limbsIdx,
			string mantleClass, int mantleIdx,
			string tailClass, int tailIdx)
		{
			BodyType = bodyType;
			Arch = arch;
			Seed = seed;
			EyesClass = eyesClass;
			EyesIdx = eyesIdx;
			MawClass = mawClass;
			MawIdx = mawIdx;
			CrestClass = crestClass;
			CrestIdx = crestIdx;
			LimbsClass = limbsClass;
			LimbsIdx = limbsIdx;
			MantleClass = mantleClass;
			MantleIdx = mantleIdx;
			TailClass = tailClass;
			TailIdx = tailIdx;
		}
	}
}

public partial class ModularCreatureRig3D : Node3D
{
	public string Uid { get; private set; } = "";
	public string Side { get; private set; } = "player";
	public (int Gx, int Gy) Coord { get; private set; }
	public bool UseHdSheetMode { get; private set; }

	private SubViewport _puppetViewport = null!;
	private Node2D _puppetRoot = null!;
	private Node2D _bodyPivot = null!;
	private Sprite2D _tailSpr = null!;
	private Sprite2D _mantleSpr = null!;
	private Sprite2D _bodySpr = null!;
	private Sprite2D _crestSpr = null!;
	private Sprite2D _eyesSpr = null!;
	private Sprite2D _mawSpr = null!;
	private readonly Sprite2D[] _legs = new Sprite2D[4];

	private readonly Dictionary<string, ImageTexture> _eyeExprs = new();
	private readonly Dictionary<string, ImageTexture> _mawExprs = new();

	private MeshInstance3D _billboardMesh = null!;
	private ShaderMaterial _billboardMat = null!;
	private MeshInstance3D _hpFillMesh = null!;
	private MeshInstance3D _shieldFillMesh = null!;
	private MeshInstance3D _auraRing = null!;
	private Texture2D? _hdSheetTex;
	private ModularBeanRig2D? _v6Rig;

	private string _classId = "tide";
	private string _animState = "idle";
	private float _phase;
	private float _blinkTimer;
	private float _springOffX;
	private float _springOffY;
	private float _velX;
	private float _velY;
	private float _hopY;
	private Vector3 _baseWorldPos;
	private bool _reducedMotion;

	public event Action<string>? UnitClicked;

	public void Setup(CreatureInstance creature, string side, int gx, int gy, ContentRegistry reg, int slotIdx, bool hdMode)
	{
		Uid = creature.Uid;
		Side = side;
		Coord = (gx, gy);
		_phase = slotIdx * 1.25f;
		_blinkTimer = 1.6f + (slotIdx % 3) * 0.9f;
		_baseWorldPos = BiopunkDioramaArena.GridToWorld(gx, gy);
		Position = _baseWorldPos;

		FrameDef frame = reg.FramesById[creature.Genome.FrameId];
		_classId = frame.ClassId;
		string hdPath = $"res://Assets/Creatures/{creature.Genome.FrameId}.png";
		if (ResourceLoader.Exists(hdPath)) _hdSheetTex = GD.Load<Texture2D>(hdPath);

		BuildPuppetViewport(creature, frame, reg);
		BuildBillboardAndBars(side);
		SetVisualMode(hdMode);
		SetPose("ready");
	}

	public void SetReducedMotion(bool reduced)
	{
		_reducedMotion = reduced;
		_v6Rig?.SetReducedMotion(reduced);
	}

	public void SetVisualMode(bool useHdSheet)
	{
		UseHdSheetMode = useHdSheet && _hdSheetTex != null;
		if (UseHdSheetMode && _hdSheetTex != null)
		{
			_billboardMat.SetShaderParameter("sprite_tex", _hdSheetTex);
			_billboardMat.SetShaderParameter("flip_x", Side == "enemy" ? 1.0f : 0.0f);
			SetPose(_animState == "ko" ? "idle" : _animState);
		}
		else
		{
			_billboardMat.SetShaderParameter("sprite_tex", _puppetViewport.GetTexture());
			_billboardMat.SetShaderParameter("uv_rect", new Vector4(0f, 0f, 1f, 1f));
			_billboardMat.SetShaderParameter("flip_x", 0.0f);
		}
	}

	public void UpdateBars(int hp, int maxHp, int shield, bool lastStandActive)
	{
		float r = Mathf.Clamp((float)hp / Math.Max(1, maxHp), 0f, 1f);
		_hpFillMesh.Scale = new Vector3(Math.Max(0.001f, r), 1f, 1f);
		_hpFillMesh.Position = new Vector3(-0.44f * (1f - r), 1.48f, 0f);
		float sr = Mathf.Clamp((float)shield / Math.Max(1, maxHp), 0f, 1f);
		_shieldFillMesh.Visible = sr > 0.001f;
		_shieldFillMesh.Scale = new Vector3(Math.Max(0.001f, sr), 1f, 1f);
		_auraRing.Visible = lastStandActive && hp > 0;
		_billboardMat.SetShaderParameter("opacity", hp > 0 ? 1.0f : 0.25f);
		if (hp <= 0) SetPose("ko");
		else if (_animState == "ko") SetPose("ready");
	}

	public void SetPose(string pose)
	{
		_animState = pose;
		int col = pose switch { "ready" => 1, "attack" => 2, "cast" => 3, _ => 0 };
		if (UseHdSheetMode)
			_billboardMat.SetShaderParameter("uv_rect", new Vector4(col * 0.25f, 0f, 0.25f, 1f));

		string expr = pose is "attack" or "cast" or "ready" ? pose : (pose == "ko" ? "hurt" : "idle");
		if (_v6Rig != null)
		{
			_v6Rig.SetEyeExpression(expr);
			_v6Rig.SetMawExpression(expr);
		}
		else
		{
			if (_eyeExprs.TryGetValue(expr, out ImageTexture? et2)) _eyesSpr.Texture = et2;
			if (_mawExprs.TryGetValue(expr, out ImageTexture? mt2)) _mawSpr.Texture = mt2;
		}
		_bodyPivot.RotationDegrees = pose == "cast" ? (Side == "player" ? -28f : 28f) : (pose == "attack" ? (Side == "player" ? 12f : -12f) : 0f);

		if (_v6Rig?.BattleAnimator != null)
		{
			if (pose == "ko") _v6Rig.BattleAnimator.SetFaintedGhost(true);
			else
			{
				_v6Rig.BattleAnimator.SetFaintedGhost(false);
				if (pose == "attack") _v6Rig.BattleAnimator.PlayAttack(BeanAttackVariant.HeavyTackle, Side == "player" ? 1f : -1f);
				else if (pose == "cast") _v6Rig.BattleAnimator.PlayAttack(BeanAttackVariant.ArcaneBurst, Side == "player" ? 1f : -1f);
			}
		}
	}

	public void Impulse(float vx, float vy) { _velX += vx; _velY += vy; }

	public async Task PlayHopAction(Vector3? targetPos, string kind, int stepMs)
	{
		if (_reducedMotion || stepMs <= 0) return;
		SetPose("ready");
		Impulse(-1.2f, 1.5f);
		Vector3 dest = targetPos.HasValue && kind == "attack"
			? _baseWorldPos.Lerp(targetPos.Value, 0.42f)
			: _baseWorldPos;

		Tween tw = CreateTween().SetParallel(true);
		tw.TweenProperty(this, "position:x", dest.X, stepMs * 0.26f / 1000f);
		tw.TweenProperty(this, "position:z", dest.Z, stepMs * 0.26f / 1000f);
		tw.TweenMethod(Callable.From<float>(h => _hopY = h), 0f, 0.55f, stepMs * 0.22f / 1000f);
		await ToSignal(tw, Tween.SignalName.Finished);
		if (!IsInsideTree()) return;

		SetPose(kind);
		Impulse(1.6f, -1.2f);
		SpawnPixelBurst(kind);
		await ToSignal(GetTree().CreateTimer(stepMs * 0.32f / 1000f), SceneTreeTimer.SignalName.Timeout);
		if (!IsInsideTree()) return;

		Tween ret = CreateTween().SetParallel(true);
		ret.TweenProperty(this, "position", _baseWorldPos, stepMs * 0.24f / 1000f);
		ret.TweenMethod(Callable.From<float>(h => _hopY = h), 0.35f, 0f, stepMs * 0.24f / 1000f);
		await ToSignal(ret, Tween.SignalName.Finished);
		if (IsInsideTree()) { _hopY = 0f; SetPose("ready"); Impulse(0.8f, -0.8f); }
	}

	public async Task PlayHitRecoil(int stepMs)
	{
		if (_reducedMotion || stepMs <= 0) return;
		Impulse(2.1f, -1.8f);
		_billboardMat.SetShaderParameter("flash_amount", 0.9f);
		SpawnPixelBurst("hit");
		float dir = Side == "player" ? -0.24f : 0.24f;
		Tween tw = CreateTween();
		tw.TweenProperty(this, "position:x", _baseWorldPos.X + dir, stepMs * 0.16f / 1000f);
		await ToSignal(tw, Tween.SignalName.Finished);
		if (!IsInsideTree()) return;
		_billboardMat.SetShaderParameter("flash_amount", 0.0f);
		Tween back = CreateTween();
		back.TweenProperty(this, "position", _baseWorldPos, stepMs * 0.18f / 1000f);
	}

	public void SpawnPixelBurst(string kind)
	{
		if (_reducedMotion || !IsInsideTree()) return;
		var lut = QuadrupedPartArt.GetLut(_classId);
		Color col = kind == "heal" ? new Color("6ee7b7") : kind == "shield" ? new Color("7dd3fc") : lut.Accent;
		var burst = new GpuParticles3D
		{
			OneShot = true,
			Explosiveness = 0.95f,
			Amount = kind == "cast" ? 18 : 12,
			Lifetime = 0.55,
			Position = new Vector3(0, 0.55f, 0),
			ProcessMaterial = new ParticleProcessMaterial
			{
				EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere,
				EmissionSphereRadius = 0.22f,
				Direction = new Vector3(0, 1, 0),
				Spread = 110f,
				InitialVelocityMin = 1.6f,
				InitialVelocityMax = 3.2f,
				Gravity = new Vector3(0, -4.5f, 0),
				Color = col,
			},
			DrawPass1 = new QuadMesh
			{
				Size = new Vector2(0.08f, 0.08f),
				Material = new StandardMaterial3D
				{
					BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
					ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
					VertexColorUseAsAlbedo = true,
				},
			},
		};
		AddChild(burst);
		burst.Emitting = true;
		GetTree().CreateTimer(0.8).Timeout += () => { if (IsInstanceValid(burst)) burst.QueueFree(); };
	}

	public override void _Process(double delta)
	{
		float dt = Math.Min(0.05f, (float)delta);
		float t = (float)Time.GetTicksMsec() * 0.001f + _phase;

		float ax = -180f * _springOffX - 14f * _velX;
		float ay = -180f * _springOffY - 14f * _velY;
		_velX += ax * dt; _velY += ay * dt;
		_springOffX += _velX * dt; _springOffY += _velY * dt;

		bool alive = _animState != "ko";
		float breath = (!_reducedMotion && alive) ? Mathf.Sin(t * 3.8f) * 0.035f : 0f;
		float sx = Mathf.Clamp(1f + _springOffX - breath, 0.72f, 1.32f);
		float sy = Mathf.Clamp(1f + _springOffY + breath, 0.72f, 1.32f);
		_billboardMesh.Scale = new Vector3(sx, sy, 1f);
		_billboardMesh.Position = new Vector3(0, 0.72f + _hopY, 0);

		if (_v6Rig != null)
		{
			_v6Rig.Animate(dt, t, alive, _animState);
		}
		else if (!_reducedMotion && alive)
		{
			_tailSpr.RotationDegrees = Mathf.Sin(t * 5.2f) * 14f;
			_crestSpr.RotationDegrees = Mathf.Sin(t * 3.6f) * 5f;
			_mantleSpr.Position = new Vector2(_mantleSpr.Position.X, -10f + Mathf.Sin(t * 3.8f) * 1.4f);
			for (int i = 0; i < 4; i++)
			{
				float stride = _animState == "attack" ? Mathf.Sin(t * 14f + i * 1.6f) * 28f : 0f;
				_legs[i].RotationDegrees = stride;
			}
			_blinkTimer -= dt;
			if (_blinkTimer <= 0f && _animState == "ready")
			{
				_eyesSpr.Texture = _eyeExprs["blink"];
				if (_blinkTimer <= -0.14f)
				{
					_eyesSpr.Texture = _eyeExprs["ready"];
					_blinkTimer = 2.6f + (_phase % 1.8f);
				}
			}
		}
	}

	private void BuildPuppetViewport(CreatureInstance creature, FrameDef frame, ContentRegistry reg)
	{
		bool hasV6 = ResourceLoader.Exists("res://assets/creatures/bean_v6/bodies/body_normal.png");
		_puppetViewport = new SubViewport
		{
			Size = hasV6 ? new Vector2I(256, 256) : new Vector2I(160, 160),
			TransparentBg = true,
			RenderTargetUpdateMode = SubViewport.UpdateMode.Always,
			CanvasItemDefaultTextureFilter = Viewport.DefaultCanvasItemTextureFilter.Nearest,
		};
		AddChild(_puppetViewport);

		if (hasV6)
		{
			string arch = MapClassToV6(_classId);
			string[] bodyTypes = { "normal", "curly", "spiky", "sumo", "fuzzy", "bigyak" };
			int seed = Math.Abs((creature.Uid ?? "bean").GetHashCode());
			string bodyType = bodyTypes[seed % bodyTypes.Length];
			int PartIdx(string slot) => (Math.Abs((creature.Genome.Parts.TryGetValue(slot, out string? p) ? p : slot).GetHashCode()) % 6) + 1;
			string PartCls(string slot) => reg.PartsById.TryGetValue(creature.Genome.Parts.GetValueOrDefault(slot, ""), out PartDef? pd) ? MapClassToV6(pd.ClassId) : arch;

			_v6Rig = new ModularBeanRig2D
			{
				AssetRootPath = "res://assets/creatures/bean_v6",
				PaletteClassId = _classId,
				Position = new Vector2(128, 136),
				Scale = new Vector2(Side == "enemy" ? -0.95f : 0.95f, 0.95f),
			};
			_puppetViewport.AddChild(_v6Rig);
			_v6Rig.LoadPartSet(new ModularBeanRig2D.BeanPartLoadout(
				bodyType, arch, seed % 5,
				PartCls("eyes"), PartIdx("eyes"),
				PartCls("maw"), PartIdx("maw"),
				PartCls("crest"), PartIdx("crest"),
				PartCls("limbs"), PartIdx("limbs"),
				PartCls("mantle"), PartIdx("mantle"),
				PartCls("tail"), PartIdx("tail")));

			_puppetRoot = new Node2D { Visible = false };
			_bodyPivot = new Node2D();
			_tailSpr = new Sprite2D(); _mantleSpr = new Sprite2D(); _bodySpr = new Sprite2D();
			_crestSpr = new Sprite2D(); _eyesSpr = new Sprite2D(); _mawSpr = new Sprite2D();
			for (int i = 0; i < 4; i++) _legs[i] = new Sprite2D();
			_puppetViewport.AddChild(_puppetRoot);
			return;
		}

		float dirScale = Side == "enemy" ? -2.1f : 2.1f;
		_puppetRoot = new Node2D { Position = new Vector2(80, 92), Scale = new Vector2(dirScale, 2.1f) };
		_puppetViewport.AddChild(_puppetRoot);

		_bodyPivot = new Node2D();
		_puppetRoot.AddChild(_bodyPivot);

		PartDef? tail = reg.PartsById.GetValueOrDefault(creature.Genome.Parts["tail"]);
		PartDef? mantle = reg.PartsById.GetValueOrDefault(creature.Genome.Parts["mantle"]);
		PartDef? limbs = reg.PartsById.GetValueOrDefault(creature.Genome.Parts["limbs"]);
		PartDef? crest = reg.PartsById.GetValueOrDefault(creature.Genome.Parts["crest"]);
		PartDef? eyes = reg.PartsById.GetValueOrDefault(creature.Genome.Parts["eyes"]);

		_tailSpr = MakePartSprite(QuadrupedPartArt.BuildTailTexture(_classId, tail?.Art.Shape ?? ""), new Vector2(-18, -4));
		_mantleSpr = MakePartSprite(QuadrupedPartArt.BuildMantleTexture(_classId, mantle?.Art.Shape ?? ""), new Vector2(-4, -10));
		_bodySpr = MakePartSprite(QuadrupedPartArt.BuildBodyTexture(_classId, frame.Rig), Vector2.Zero);

		Texture2D legTex = QuadrupedPartArt.BuildLegTexture(_classId, limbs?.Art.Accent ?? "");
		Vector2[] legOffsets = { new(-13, 12), new(-4, 14), new(8, 14), new(15, 11) };
		for (int i = 0; i < 4; i++)
		{
			_legs[i] = MakePartSprite(legTex, legOffsets[i]);
			_bodyPivot.AddChild(_legs[i]);
		}

		_bodyPivot.AddChild(_tailSpr);
		_bodyPivot.AddChild(_mantleSpr);
		_bodyPivot.AddChild(_bodySpr);

		_crestSpr = MakePartSprite(QuadrupedPartArt.BuildEarOrCrestTexture(_classId, crest?.Art.Shape ?? ""), new Vector2(4, -18));
		_bodyPivot.AddChild(_crestSpr);

		string eyeShape = eyes?.Art.Shape ?? "";
		foreach (string k in new[] { "idle", "ready", "attack", "cast", "blink" })
			_eyeExprs[k] = QuadrupedPartArt.BuildEyesTexture(k, eyeShape);
		foreach (string k in new[] { "idle", "ready", "attack", "cast" })
			_mawExprs[k] = QuadrupedPartArt.BuildMawTexture(k);

		_eyesSpr = MakePartSprite(_eyeExprs["ready"], new Vector2(10, -3));
		_mawSpr = MakePartSprite(_mawExprs["ready"], new Vector2(12, 4));
		_bodyPivot.AddChild(_eyesSpr);
		_bodyPivot.AddChild(_mawSpr);
	}

	private static string MapClassToV6(string classId) => classId switch
	{
		"tide" => "marine",
		"ember" => "dragon",
		"bloom" => "flora",
		"gale" => "aerial",
		"stone" => "fauna",
		"umbra" => "nox",
		_ => "aerial",
	};

	private static Sprite2D MakePartSprite(Texture2D tex, Vector2 pos) => new()
	{
		Texture = tex,
		Position = pos,
		TextureFilter = CanvasItem.TextureFilterEnum.Nearest,
	};

	private void BuildBillboardAndBars(string side)
	{
		_billboardMat = new ShaderMaterial { Shader = GD.Load<Shader>("res://Shaders/creature_billboard.gdshader") };
		_billboardMesh = new MeshInstance3D
		{
			Mesh = new QuadMesh { Size = new Vector2(1.42f, 1.42f) },
			MaterialOverride = _billboardMat,
			CastShadow = GeometryInstance3D.ShadowCastingSetting.On,
			Position = new Vector3(0, 0.72f, 0),
		};
		AddChild(_billboardMesh);

		_auraRing = new MeshInstance3D
		{
			Mesh = new TorusMesh { InnerRadius = 0.44f, OuterRadius = 0.50f },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color("f2b84b"),
				EmissionEnabled = true,
				Emission = new Color("f2b84b"),
				EmissionEnergyMultiplier = 1.8f,
			},
			Position = new Vector3(0, 0.04f, 0),
			Visible = false,
		};
		AddChild(_auraRing);

		var barBg = new MeshInstance3D
		{
			Mesh = new QuadMesh { Size = new Vector2(0.92f, 0.12f) },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color("181b22"),
				BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			},
			Position = new Vector3(0, 1.48f, 0),
		};
		AddChild(barBg);

		_hpFillMesh = new MeshInstance3D
		{
			Mesh = new QuadMesh { Size = new Vector2(0.88f, 0.08f) },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = side == "player" ? new Color("52b788") : new Color("f06d54"),
				BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			},
			Position = new Vector3(0, 1.48f, 0.005f),
		};
		AddChild(_hpFillMesh);

		_shieldFillMesh = new MeshInstance3D
		{
			Mesh = new QuadMesh { Size = new Vector2(0.88f, 0.05f) },
			MaterialOverride = new StandardMaterial3D
			{
				AlbedoColor = new Color("7dbfe8"),
				BillboardMode = BaseMaterial3D.BillboardModeEnum.FixedY,
				ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
			},
			Position = new Vector3(0, 1.56f, 0.005f),
			Visible = false,
		};
		AddChild(_shieldFillMesh);

		var area = new Area3D();
		area.AddChild(new CollisionShape3D { Shape = new SphereShape3D { Radius = 0.58f }, Position = new Vector3(0, 0.55f, 0) });
		area.InputEvent += (_, ev, _, _, _) =>
		{
			if (ev is InputEventMouseButton mb && mb.Pressed && mb.ButtonIndex == MouseButton.Left)
				UnitClicked?.Invoke(Uid);
		};
		AddChild(area);
	}
}
