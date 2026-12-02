import Phaser from 'phaser';

export const HD2D_PIPELINE_KEY = 'HD2DLitSprite';

const FRAG_SHADER = `
#define SHADER_NAME HD2D_LIT_SPRITE_FS
#ifdef GL_FRAGMENT_PRECISION_HIGH
precision highp float;
#else
precision mediump float;
#endif

uniform sampler2D uMainSampler;
uniform vec2 uTexelSize;
uniform float uLightIntensity;
uniform float uRimStrength;
uniform float uFlash;

varying vec2 outTexCoord;
varying float outTintEffect;
varying vec4 outTint;

void main () {
  vec4 texture = texture2D(uMainSampler, outTexCoord);
  if (texture.a <= 0.01) {
    discard;
  }

  vec4 texel = vec4(outTint.bgr * outTint.a, outTint.a);
  vec4 color = texture * texel;
  if (outTintEffect == 1.0) {
    color.rgb = mix(texture.rgb, outTint.bgr * outTint.a, texture.a);
  } else if (outTintEffect == 2.0) {
    color = texel;
  }

  float aTL = texture2D(uMainSampler, outTexCoord + vec2(-uTexelSize.x, -uTexelSize.y)).a;
  float aBR = texture2D(uMainSampler, outTexCoord + vec2(uTexelSize.x, uTexelSize.y)).a;
  float luma = dot(color.rgb, vec3(0.299, 0.587, 0.114));
  float nonOutline = smoothstep(0.10, 0.24, luma);

  // Directional top-left warm golden rim-lighting & cool indigo lower-right depth bounce
  float rimFactor = (1.0 - aTL) * uRimStrength * nonOutline;
  float shadowFactor = (1.0 - aBR) * uLightIntensity * nonOutline;
  vec3 warmSun = vec3(1.0, 0.90, 0.62);
  vec3 coolBounce = vec3(0.17, 0.21, 0.35);

  color.rgb = mix(color.rgb, warmSun, clamp(rimFactor * 0.55, 0.0, 0.55));
  color.rgb = mix(color.rgb, coolBounce, clamp(shadowFactor * 0.45, 0.0, 0.40));
  color.rgb = mix(color.rgb, vec3(1.0, 0.97, 0.88), clamp(uFlash, 0.0, 1.0));

  gl_FragColor = color;
}
`;

export class HD2DLitSpritePipeline extends Phaser.Renderer.WebGL.Pipelines.SinglePipeline {
  private flashAmount = 0;

  constructor(game: Phaser.Game) {
    super({
      game,
      fragShader: FRAG_SHADER,
    });
  }

  override onBoot(): void {
    this.set2f('uTexelSize', 1 / 256, 1 / 64);
    this.set1f('uLightIntensity', 0.32);
    this.set1f('uRimStrength', 0.45);
    this.set1f('uFlash', this.flashAmount);
  }

  override onBind(gameObject?: Phaser.GameObjects.GameObject): void {
    super.onBind(gameObject);
    this.set1f('uFlash', this.flashAmount);
    if (gameObject && 'texture' in gameObject) {
      const sprite = gameObject as Phaser.GameObjects.Sprite;
      const src = sprite.texture.getSourceImage();
      const w = src && 'width' in src ? Number(src.width) : 256;
      const h = src && 'height' in src ? Number(src.height) : 64;
      this.set2f('uTexelSize', 1 / Math.max(1, w), 1 / Math.max(1, h));
    }
  }

  setFlash(amount: number): void {
    this.flashAmount = Math.max(0, Math.min(1, amount));
  }
}

export function registerHD2DPipeline(game: Phaser.Game): boolean {
  if (!(game.renderer instanceof Phaser.Renderer.WebGL.WebGLRenderer)) {
    return false;
  }
  const pipelines = game.renderer.pipelines;
  if (!pipelines.has(HD2D_PIPELINE_KEY)) {
    pipelines.add(HD2D_PIPELINE_KEY, new HD2DLitSpritePipeline(game));
  }
  return true;
}

export function applyHD2DPipeline(sprite: Phaser.GameObjects.Sprite): void {
  const renderer = sprite.scene.game.renderer;
  if (!(renderer instanceof Phaser.Renderer.WebGL.WebGLRenderer)) {
    return;
  }
  if (renderer.pipelines.has(HD2D_PIPELINE_KEY)) {
    sprite.setPipeline(HD2D_PIPELINE_KEY);
  }
}
