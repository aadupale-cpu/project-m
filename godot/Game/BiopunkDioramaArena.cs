#nullable enable
using Godot;
using System;
using System.Collections.Generic;

namespace ProjectMenagerie.Game;

public partial class BiopunkDioramaArena : Node3D
{
    public const int Cols = 7;
    public const int Rows = 5;
    public const float TileSize = 1.25f;

    private readonly List<OmniLight3D> _lanternLights = new();
    private readonly List<MeshInstance3D> _highlightTiles = new();
    private readonly List<ShaderMaterial> _bioMaterials = new();
    private Camera3D _camera = null!;
    private Node3D _highlightsRoot = null!;
    private float _time;
    private int _cameraPreset;
    private Vector3 _focusOffset = Vector3.Zero;
    private bool _gridVisible = true;
    private bool _reducedMotion;

    private static readonly (Vector3 Pos, Vector3 Look)[] CameraPresets =
    {
        (new Vector3(-7.6f, 6.4f, 8.2f), new Vector3(0.3f, 0.35f, -0.1f)),
        (new Vector3(-8.4f, 4.3f, 7.6f), new Vector3(0.4f, 0.65f, -0.15f)),
        (new Vector3(-6.2f, 9.2f, 6.8f), new Vector3(0.1f, 0.25f, 0.0f)),
    };

    public Camera3D Camera => _camera;
    public bool ReducedMotion { get => _reducedMotion; set => _reducedMotion = value; }

    public override void _Ready()
    {
        BuildEnvironmentAndLights();
        BuildBastionIsland();
        BuildBiopunkArchitecture();
        BuildWaterAndWaterfall();
        BuildForestBokehAndParticles();
        _highlightsRoot = new Node3D { Name = "TacticalHighlights" };
        AddChild(_highlightsRoot);
    }

    public static float GetElevationAt(int gx, int gy)
    {
        if (gx >= 5 && gy <= 3) return 0.50f;
        if (gx == 4 && gy <= 3) return 0.28f;
        if (gx == 3 && gy <= 2) return 0.14f;
        return 0.0f;
    }

    public static Vector3 GridToWorld(int gx, int gy)
    {
        float wx = (gx - (Cols - 1) * 0.5f) * TileSize;
        float wz = (gy - (Rows - 1) * 0.5f) * TileSize;
        float wy = GetElevationAt(gx, gy);
        return new Vector3(wx, wy, wz);
    }

    public void CycleCameraPreset()
    {
        _cameraPreset = (_cameraPreset + 1) % CameraPresets.Length;
    }

    public void SetGridVisible(bool visible)
    {
        _gridVisible = visible;
        _highlightsRoot.Visible = visible;
    }

    public void SetFocusTarget(Vector3 worldPos)
    {
        _focusOffset = worldPos * 0.14f;
    }

    public void ResetFocus() => _focusOffset = Vector3.Zero;

    public void UpdateTacticalHighlights(
        IEnumerable<(int Gx, int Gy)> allyCoords,
        IEnumerable<(int Gx, int Gy)> targetCoords,
        (int Gx, int Gy)? selectedCoord)
    {
        foreach (MeshInstance3D m in _highlightTiles) m.QueueFree();
        _highlightTiles.Clear();
        _highlightsRoot.Visible = _gridVisible;

        foreach (var c in allyCoords) SpawnTileGlow(c.Gx, c.Gy, new Color(0.24f, 0.58f, 1.0f, 0.42f));
        foreach (var c in targetCoords) SpawnTileGlow(c.Gx, c.Gy, new Color(1.0f, 0.66f, 0.14f, 0.50f));
        if (selectedCoord.HasValue)
            SpawnTileGlow(selectedCoord.Value.Gx, selectedCoord.Value.Gy, new Color(1.0f, 0.92f, 0.36f, 0.72f));
    }

    public override void _Process(double delta)
    {
        float dt = (float)delta;
        _time += dt;
        var (basePos, baseLook) = CameraPresets[_cameraPreset];
        Vector3 breath = _reducedMotion
            ? Vector3.Zero
            : new Vector3(Mathf.Sin(_time * 0.55f) * 0.08f, Mathf.Sin(_time * 0.8f) * 0.05f, 0);
        _camera.Position = _camera.Position.Lerp(basePos + _focusOffset + breath, Math.Min(1f, dt * 4.5f));
        _camera.LookAt(baseLook + _focusOffset * 0.6f, Vector3.Up);

        for (int i = 0; i < _lanternLights.Count; i++)
        {
            if (_reducedMotion) { _lanternLights[i].LightEnergy = 1.6f; continue; }
            _lanternLights[i].LightEnergy = 1.45f + 0.32f * Mathf.Sin(_time * 7.2f + i * 2.1f);
        }
    }

    private void SpawnTileGlow(int gx, int gy, Color col)
    {
        Vector3 pos = GridToWorld(gx, gy);
        var mat = new StandardMaterial3D
        {
            AlbedoColor = col,
            EmissionEnabled = true,
            Emission = col,
            EmissionEnergyMultiplier = 1.4f,
            Transparency = BaseMaterial3D.TransparencyEnum.Alpha,
            ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
        };
        var tile = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(TileSize * 0.88f, 0.03f, TileSize * 0.88f) },
            MaterialOverride = mat,
            Position = new Vector3(pos.X, pos.Y + 0.03f, pos.Z),
        };
        _highlightsRoot.AddChild(tile);
        _highlightTiles.Add(tile);
    }

    private void BuildEnvironmentAndLights()
    {
        var env = new Godot.Environment
        {
            BackgroundMode = Godot.Environment.BGMode.Color,
            BackgroundColor = new Color("151d1a"),
            AmbientLightSource = Godot.Environment.AmbientSource.Color,
            AmbientLightColor = new Color("47546e"),
            AmbientLightEnergy = 0.72f,
            TonemapMode = Godot.Environment.ToneMapper.Aces,
            GlowEnabled = true,
            GlowIntensity = 0.45f,
            GlowBloom = 0.22f,
            FogEnabled = true,
            FogLightColor = new Color("22302b"),
            FogLightEnergy = 0.65f,
            FogDensity = 0.018f,
        };
        var attrs = new CameraAttributesPractical
        {
            DofBlurFarEnabled = true,
            DofBlurFarDistance = 16.5f,
            DofBlurFarTransition = 5.0f,
            DofBlurNearEnabled = true,
            DofBlurNearDistance = 7.5f,
            DofBlurAmount = 0.12f,
        };
        AddChild(new WorldEnvironment { Environment = env, CameraAttributes = attrs });

        var sun = new DirectionalLight3D
        {
            LightColor = new Color("ffe6a8"),
            LightEnergy = 2.05f,
            ShadowEnabled = true,
            RotationDegrees = new Vector3(-48f, -38f, 0f),
        };
        AddChild(sun);

        var rimFill = new DirectionalLight3D
        {
            LightColor = new Color("7490c7"),
            LightEnergy = 0.48f,
            ShadowEnabled = false,
            RotationDegrees = new Vector3(-25f, 140f, 0f),
        };
        AddChild(rimFill);

        _camera = new Camera3D
        {
            Fov = 24f,
            Position = CameraPresets[0].Pos,
            Attributes = attrs,
            Current = true,
        };
        AddChild(_camera);
        _camera.LookAt(CameraPresets[0].Look, Vector3.Up);
    }

    private void BuildBastionIsland()
    {
        StandardMaterial3D sandstoneMat = PixelTextureFactory.NearestMaterial(PixelTextureFactory.MakeSandstoneTileTexture(), 0.85f);
        StandardMaterial3D mossyMat = PixelTextureFactory.NearestMaterial(PixelTextureFactory.MakeMossyBrickTexture(), 0.90f);

        // Massive under-cliff catacomb foundation slab
        var slab = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(Cols * TileSize + 0.9f, 1.8f, Rows * TileSize + 0.9f) },
            MaterialOverride = mossyMat,
            Position = new Vector3(0f, -1.05f, 0f),
        };
        AddChild(slab);

        for (int gx = 0; gx < Cols; gx++)
        {
            for (int gy = 0; gy < Rows; gy++)
            {
                bool isPool = gx == 0 && gy >= Rows - 2;
                if (isPool) continue;
                float elev = GetElevationAt(gx, gy);
                bool isBorder = gx == 0 || gx == Cols - 1 || gy == 0 || gy == Rows - 1;
                float blockH = 0.45f + elev;
                Vector3 pos = GridToWorld(gx, gy);
                var block = new MeshInstance3D
                {
                    Mesh = new BoxMesh { Size = new Vector3(TileSize * 0.97f, blockH, TileSize * 0.97f) },
                    MaterialOverride = isBorder ? mossyMat : sandstoneMat,
                    Position = new Vector3(pos.X, pos.Y - blockH * 0.5f, pos.Z),
                };
                AddChild(block);
            }
        }
    }

    private void BuildBiopunkArchitecture()
    {
        StandardMaterial3D boneMat = PixelTextureFactory.NearestMaterial(PixelTextureFactory.MakeBoneRibTexture(), 0.68f);
        StandardMaterial3D mossyMat = PixelTextureFactory.NearestMaterial(PixelTextureFactory.MakeMossyBrickTexture(), 0.88f);
        Shader bioShader = GD.Load<Shader>("res://Shaders/bio_pulse.gdshader");
        var bioMat = new ShaderMaterial { Shader = bioShader };
        _bioMaterials.Add(bioMat);

        // Corner weathered stone & sinew pillars + flickering brass reliquary lanterns
        Vector3[] pillarCoords =
        {
            GridToWorld(0, 0),
            GridToWorld(Cols - 1, 0),
            GridToWorld(0, Rows - 1),
            GridToWorld(Cols - 1, Rows - 1),
        };
        foreach (Vector3 pc in pillarCoords)
        {
            var pillar = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.24f, BottomRadius = 0.30f, Height = 1.65f, RadialSegments = 8 },
                MaterialOverride = mossyMat,
                Position = new Vector3(pc.X, pc.Y + 0.82f, pc.Z),
            };
            AddChild(pillar);

            var sinew = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.26f, BottomRadius = 0.32f, Height = 0.72f, RadialSegments = 8 },
                MaterialOverride = bioMat,
                Position = new Vector3(pc.X, pc.Y + 0.38f, pc.Z),
            };
            AddChild(sinew);

            var lantern = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.24f, 0.30f, 0.24f) },
                MaterialOverride = new StandardMaterial3D
                {
                    AlbedoColor = new Color("ffd87a"),
                    EmissionEnabled = true,
                    Emission = new Color("ffaa3b"),
                    EmissionEnergyMultiplier = 2.4f,
                },
                Position = new Vector3(pc.X, pc.Y + 1.80f, pc.Z),
            };
            AddChild(lantern);

            var light = new OmniLight3D
            {
                LightColor = new Color("ffba52"),
                LightEnergy = 1.5f,
                OmniRange = 3.8f,
                Position = new Vector3(pc.X, pc.Y + 1.85f, pc.Z),
            };
            AddChild(light);
            _lanternLights.Add(light);
        }

        // Back-right Ossified Bone-Rib Archway over altar tier
        Vector3 altar = GridToWorld(Cols - 1, 1);
        var archL = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.30f, 2.3f, 0.30f) }, MaterialOverride = boneMat, Position = new Vector3(altar.X + 0.2f, altar.Y + 1.15f, altar.Z - 0.8f) };
        var archR = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.30f, 2.3f, 0.30f) }, MaterialOverride = boneMat, Position = new Vector3(altar.X + 0.2f, altar.Y + 1.15f, altar.Z + 0.8f) };
        var archTop = new MeshInstance3D { Mesh = new BoxMesh { Size = new Vector3(0.36f, 0.34f, 2.1f) }, MaterialOverride = boneMat, Position = new Vector3(altar.X + 0.2f, altar.Y + 2.3f, altar.Z) };
        var relicVeins = new MeshInstance3D { Mesh = new TorusMesh { InnerRadius = 0.22f, OuterRadius = 0.32f }, MaterialOverride = bioMat, Position = new Vector3(altar.X + 0.1f, altar.Y + 2.0f, altar.Z), RotationDegrees = new Vector3(0f, 0f, 90f) };
        AddChild(archL); AddChild(archR); AddChild(archTop); AddChild(relicVeins);
    }

    private void BuildWaterAndWaterfall()
    {
        Shader waterShader = GD.Load<Shader>("res://Shaders/water_flow.gdshader");
        var poolMat = new ShaderMaterial { Shader = waterShader };
        poolMat.SetShaderParameter("is_waterfall", 0.0f);
        var fallMat = new ShaderMaterial { Shader = waterShader };
        fallMat.SetShaderParameter("is_waterfall", 1.0f);
        fallMat.SetShaderParameter("flow_speed", 1.35f);

        Vector3 poolCoord = GridToWorld(0, Rows - 1);
        var pool = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(TileSize * 1.05f, 0.24f, TileSize * 2.0f) },
            MaterialOverride = poolMat,
            Position = new Vector3(poolCoord.X, -0.14f, poolCoord.Z - TileSize * 0.5f),
        };
        AddChild(pool);

        Vector3 fallOrigin = GridToWorld(Cols - 2, Rows - 1);
        var waterfall = new MeshInstance3D
        {
            Mesh = new BoxMesh { Size = new Vector3(0.85f, 3.4f, 0.14f) },
            MaterialOverride = fallMat,
            Position = new Vector3(fallOrigin.X, -1.65f, fallOrigin.Z + TileSize * 0.54f),
        };
        AddChild(waterfall);

        // Mist foam particles at waterfall lip
        var mist = new GpuParticles3D
        {
            Amount = 24,
            Lifetime = 1.4,
            Position = new Vector3(fallOrigin.X, -0.25f, fallOrigin.Z + TileSize * 0.58f),
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
                EmissionBoxExtents = new Vector3(0.45f, 0.15f, 0.15f),
                Direction = new Vector3(0, 1, 0.4f),
                Gravity = new Vector3(0, -1.8f, 0),
                InitialVelocityMin = 0.5f,
                InitialVelocityMax = 1.2f,
                Color = new Color("d6faff"),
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
        AddChild(mist);
    }

    private void BuildForestBokehAndParticles()
    {
        Shader swayShader = GD.Load<Shader>("res://Shaders/foliage_sway.gdshader");
        var swayMat = new ShaderMaterial { Shader = swayShader };

        for (int i = 0; i < 10; i++)
        {
            int gx = i < 5 ? i : Cols - 1;
            int gy = i < 5 ? 0 : i - 5;
            Vector3 p = GridToWorld(gx, gy);
            var bush = new MeshInstance3D
            {
                Mesh = new BoxMesh { Size = new Vector3(0.42f, 0.48f, 0.42f) },
                MaterialOverride = swayMat,
                Position = new Vector3(p.X + (gx == 0 ? -0.45f : 0.45f), p.Y + 0.24f, p.Z - 0.35f),
            };
            AddChild(bush);
        }

        // Background forest bokeh silhouettes pushed back for DoF framing
        StandardMaterial3D treeMat = PixelTextureFactory.NearestMaterial(PixelTextureFactory.MakeBackdropTreeTexture(), 0.95f);
        for (int i = 0; i < 12; i++)
        {
            float angle = -1.1f + i * 0.28f;
            float dist = 9.5f + (i % 3) * 2.2f;
            var tree = new MeshInstance3D
            {
                Mesh = new CylinderMesh { TopRadius = 0.45f + (i % 3) * 0.25f, BottomRadius = 0.8f, Height = 5.5f, RadialSegments = 6 },
                MaterialOverride = treeMat,
                Position = new Vector3(Mathf.Cos(angle) * dist + 2.5f, -0.4f, Mathf.Sin(angle) * dist - 4.0f),
            };
            AddChild(tree);
        }

        // Diagonal volumetric golden sunbeams from top-left
        var sunShader = GD.Load<Shader>("res://Shaders/sunbeam.gdshader");
        var sunMat = new ShaderMaterial { Shader = sunShader };
        for (int i = 0; i < 3; i++)
        {
            var beam = new MeshInstance3D
            {
                Mesh = new QuadMesh { Size = new Vector2(2.1f, 11.0f) },
                MaterialOverride = sunMat,
                Position = new Vector3(-2.6f + i * 2.2f, 3.2f, -1.8f + i * 0.9f),
                RotationDegrees = new Vector3(-18f, -35f, -34f),
                CastShadow = GeometryInstance3D.ShadowCastingSetting.Off,
            };
            AddChild(beam);
        }

        // Floating golden spore/sunlight dust motes across the arena
        var motes = new GpuParticles3D
        {
            Amount = 38,
            Lifetime = 5.5,
            ProcessMaterial = new ParticleProcessMaterial
            {
                EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box,
                EmissionBoxExtents = new Vector3(5.2f, 2.4f, 4.0f),
                Direction = new Vector3(0.4f, 0.25f, 0.1f),
                Gravity = Vector3.Zero,
                InitialVelocityMin = 0.12f,
                InitialVelocityMax = 0.34f,
                Color = new Color("ffe48a"),
            },
            DrawPass1 = new QuadMesh
            {
                Size = new Vector2(0.06f, 0.06f),
                Material = new StandardMaterial3D
                {
                    BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled,
                    ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded,
                    VertexColorUseAsAlbedo = true,
                },
            },
        };
        AddChild(motes);
    }
}
