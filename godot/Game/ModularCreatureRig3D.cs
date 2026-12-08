#nullable enable
using Godot;
using Liela.Creatures;
using Liela.Visuals;
using ProjectMenagerie.Core;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace ProjectMenagerie.Game;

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

    public void SetReducedMotion(bool reduced) => _reducedMotion = reduced;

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

        string expr = pose is "attack" or "cast" or "ready" ? pose : "idle";
        if (_eyeExprs.TryGetValue(expr, out ImageTexture? et)) _eyesSpr.Texture = et;
        if (_mawExprs.TryGetValue(expr, out ImageTexture? mt)) _mawSpr.Texture = mt;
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

        if (!_reducedMotion && alive && _v6Rig == null)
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
