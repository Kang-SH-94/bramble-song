// 역할: 메뉴 "Bramble Song → 그림 만들기"로 그림 원본(Art/Source/*.txt)을 PNG 그림, 그림 표, 스프라이트 아틀라스로 만든다.
// 붙이는 곳: 없음 (에디터 메뉴). 결과물은 Art/Generated 아래에 생기고 git에 올리지 않는다(작업 규칙 4번).
// 묻지 않고 덮어쓴다. Play 중에는 만들지 않고 안내만 띄운다.
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using BrambleSong.Logic;
using UnityEditor;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.U2D;

namespace BrambleSong.Art.EditorTools
{
    public static class PixelArtBuilder
    {
        private const string GeneratedRoot = "Assets/_Project/Art/Generated";
        private const string SpritesFolder = GeneratedRoot + "/Sprites";
        private const string ResourcesFolder = GeneratedRoot + "/Resources";
        private const string LibraryPath = ResourcesFolder + "/" + PixelArtLibrary.ResourcePath + ".asset";
        private const string AtlasPath = GeneratedRoot + "/PixelArt.spriteatlasv2";

        [MenuItem("Bramble Song/그림 만들기 (Build Pixel Art)")]
        public static void BuildFromMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Play를 멈춘 뒤 다시 눌러 주세요. (그림 만들기)");
                var w = EditorWindow.focusedWindow;
                if (w != null) w.ShowNotification(new GUIContent("Play를 멈춘 뒤 다시 눌러 주세요"));
                return;
            }
            Build();
        }

        /// <summary>그림을 만든다. 모든 그림이 Sprite로 들어갔으면 true.</summary>
        public static bool Build()
        {
            var root = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory());
            if (root == null)
            {
                Debug.LogError("그림 원본 폴더가 없다: " + PixelArtSources.SourceFolder);
                return false;
            }
            var sprites = PixelArtSources.LoadAll(root);
            foreach (var p in PixelArtSources.FindProblems(sprites)) Debug.LogWarning("그림 규칙: " + p);

            Directory.CreateDirectory(SpritesFolder);
            Directory.CreateDirectory(ResourcesFolder);

            // 1) PNG 쓰기 (바뀐 것만) + 처음 만드는 그림은 GUID를 경로로 정해 둔다
            var wanted = new HashSet<string>();
            int written = 0;
            foreach (var s in sprites)
            {
                foreach (var f in s.Frames)
                {
                    var path = SpritesFolder + "/" + f.Key + ".png";
                    wanted.Add(path);
                    var png = Encode(s.Width, s.Height, f.Pixels);
                    // .meta에 가져오기 설정을 미리 적어 둔다: Unity가 처음 가져올 때부터 Sprite로 들어온다.
                    // 왜: 프로젝트 기본값이 3D라 설정 없는 새 PNG는 일반 텍스처(Default)로 들어오고, 뒤에서 설정을 바꿔
                    // 다시 가져오는 방법은 실제 PC에서 293장 모두 Sprite가 안 생겨 실패했다.
                    bool metaChanged = EnsureSpriteMeta(path, s);
                    bool pngSame = File.Exists(path) && SameBytes(File.ReadAllBytes(path), png);
                    if (pngSame && !metaChanged) continue;
                    if (!pngSame) File.WriteAllBytes(path, png);
                    written++;
                }
            }
            // 원본에서 지운 그림은 결과물에서도 지운다 (쓰지 않는 에셋은 바로 지운다, 작업 규칙 1번)
            foreach (var old in Directory.GetFiles(SpritesFolder, "*.png"))
            {
                var p = old.Replace('\\', '/');
                if (wanted.Contains(p)) continue;
                File.Delete(p);
                if (File.Exists(p + ".meta")) File.Delete(p + ".meta");
            }
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            // 2) 가져오기 설정: 16 PPU, 점 필터(번짐 없음), 압축 없음, 기준점
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (var s in sprites)
                    foreach (var f in s.Frames)
                    {
                        var ti = AssetImporter.GetAtPath(SpritesFolder + "/" + f.Key + ".png") as TextureImporter;
                        if (ti != null && ApplyImportSettings(ti, s)) ti.SaveAndReimport();
                    }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            // 2-1) 확인: 가져오기가 늦거나 설정이 안 먹어 Sprite가 안 생긴 그림은 하나씩 다시 가져온다.
            // 왜: 프로젝트가 3D 기본값이라 새 PNG는 먼저 일반 텍스처로 들어온다. 설정 바꾸기가 한 번에 안 먹으면 그림 표가 비어
            // Play 화면이 단색 덩어리로만 나왔다.
            int missing = RetryMissingSprites(sprites);

            // 3) 그림 표. 아틀라스보다 먼저 저장해 둔다: 아틀라스에서 문제가 나도 그림 표는 남게.
            BuildLibrary(sprites);
            AssetDatabase.SaveAssets();
            // 4) 아틀라스: 같은 화면에 함께 나오는 작은 그림이 많아 하나로 묶어 그리기 호출을 줄인다
            try
            {
                EnsureAtlas();
                AssetDatabase.SaveAssets();
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("아틀라스를 만들지 못했어요(그림은 낱장으로 쓰여요): " + e.Message);
            }
            PixelArtLibrary.ClearCache();
            if (missing > 0)
            {
                // 가져오기가 이번 호출 안에 끝나지 않았을 수 있어, 에디터가 한숨 돌린 뒤 그림 표만 한 번 더 채운다.
                EditorApplication.delayCall += () => RefillLibraryLater(sprites);
                Debug.LogWarning("그림 만들기: 아직 Sprite로 들어오지 않은 그림이 " + missing + "장 있어 잠시 뒤 다시 확인해요.");
                return false;
            }
            Debug.Log("그림 만들기 끝: 그림 " + wanted.Count + "장 (새로 쓴 것 " + written + "장)");
            return true;
        }

        private static void RefillLibraryLater(List<PixelSprite> sprites)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            int missing = RetryMissingSprites(sprites);
            BuildLibrary(sprites);
            AssetDatabase.SaveAssets();
            PixelArtLibrary.ClearCache();
            if (missing > 0)
                Debug.LogError("그림 만들기: Sprite로 들어오지 않은 그림이 " + missing + "장 있어요. 에디터 Play에서는 원본에서 바로 그려 보여 줘요. 이 줄과 바로 위 노란 줄을 알려 주세요.");
            else
                Debug.Log("그림 만들기 끝: 늦게 들어온 그림까지 그림 표에 넣었어요.");
        }

        /// <summary>Sprite가 안 생긴 그림을 하나씩 동기 가져오기로 다시 넣는다. 그래도 남은 장 수를 돌려준다.</summary>
        private static int RetryMissingSprites(List<PixelSprite> sprites)
        {
            int missing = 0;
            foreach (var s in sprites)
                foreach (var f in s.Frames)
                {
                    var path = SpritesFolder + "/" + f.Key + ".png";
                    if (AssetDatabase.LoadAssetAtPath<Sprite>(path) != null) continue;
                    var ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (ti == null)
                    {
                        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
                        ti = AssetImporter.GetAtPath(path) as TextureImporter;
                    }
                    if (ti != null)
                    {
                        ApplyImportSettings(ti, s);
                        ti.SaveAndReimport();
                    }
                    if (AssetDatabase.LoadAssetAtPath<Sprite>(path) == null)
                    {
                        if (missing < 5) Debug.LogWarning("그림 만들기: Sprite가 안 생김 " + path);
                        missing++;
                    }
                }
            return missing;
        }

        private static byte[] Encode(int w, int h, uint[] pixels)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            var cols = new Color32[pixels.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                uint p = pixels[i];
                cols[i] = new Color32((byte)(p >> 24), (byte)(p >> 16), (byte)(p >> 8), (byte)p);
            }
            tex.SetPixels32(cols);
            tex.Apply(false);
            var png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            return png;
        }

        private static bool SameBytes(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
            return true;
        }

        // 왜: 결과물 .meta는 git에 없어서 PC마다 GUID가 달라질 수 있다. 경로로 GUID를 정하면
        // 어느 PC에서 만들어도 같은 GUID라, 혹시 프리팹이 그림을 직접 가리켜도 연결이 끊기지 않는다.
        private static string StableGuid(string assetPath)
        {
            using (var md5 = MD5.Create())
            {
                var hash = md5.ComputeHash(Encoding.UTF8.GetBytes("bramble-song:" + assetPath));
                var sb = new StringBuilder(32);
                foreach (var b in hash) sb.Append(b.ToString("x2"));
                return sb.ToString();
            }
        }

        /// <summary>
        /// Sprite 가져오기 설정을 담은 .meta를 쓴다. 이미 같은 표시(userData)가 있으면 그대로 두고 false.
        /// Unity는 가져온 뒤 .meta 칸을 스스로 채워 다시 쓰지만 userData는 남기므로, 표시로 "이미 맞춤"을 알아본다.
        /// 설정: Sprite(8), Single(1), 16 PPU, Point 필터(0), 밉맵 없음, 압축 없음(0), 기준점 Custom(9), FullRect(0), Clamp(1).
        /// </summary>
        private static bool EnsureSpriteMeta(string assetPath, PixelSprite s)
        {
            float px = s.PivotX / (float)s.Width, py = s.PivotY / (float)s.Height;
            string pivot = "{x: " + px.ToString("R", CultureInfo.InvariantCulture) + ", y: " + py.ToString("R", CultureInfo.InvariantCulture) + "}";
            string marker = "bramble-pixel-v1 " + pivot + (s.Res == 1 ? "" : " res" + s.Res); // 해상도가 바뀌면 .meta를 새로 쓴다
            string metaPath = assetPath + ".meta";
            if (File.Exists(metaPath) && File.ReadAllText(metaPath).Contains(marker)) return false;
            var meta = new StringBuilder(2048);
            meta.Append("fileFormatVersion: 2\n");
            meta.Append("guid: ").Append(StableGuid(assetPath)).Append("\n");
            meta.Append("TextureImporter:\n");
            meta.Append("  internalIDToNameTable: []\n");
            meta.Append("  externalObjects: {}\n");
            meta.Append("  serializedVersion: 13\n");
            meta.Append("  mipmaps:\n    mipMapMode: 0\n    enableMipMap: 0\n    sRGBTexture: 1\n    linearTexture: 0\n");
            meta.Append("  isReadable: 0\n");
            meta.Append("  textureFormat: 1\n");
            meta.Append("  maxTextureSize: 2048\n");
            meta.Append("  textureSettings:\n    serializedVersion: 2\n    filterMode: 0\n    aniso: 1\n    mipBias: 0\n    wrapU: 1\n    wrapV: 1\n    wrapW: 1\n");
            meta.Append("  nPOTScale: 0\n");
            meta.Append("  lightmap: 0\n");
            meta.Append("  compressionQuality: 50\n");
            meta.Append("  spriteMode: 1\n");
            meta.Append("  spriteExtrude: 1\n");
            meta.Append("  spriteMeshType: 0\n");
            meta.Append("  alignment: 9\n");
            meta.Append("  spritePivot: ").Append(pivot).Append("\n");
            meta.Append("  spritePixelsToUnits: ").Append(s.PixelsPerUnit).Append("\n");
            meta.Append("  spriteBorder: {x: 0, y: 0, z: 0, w: 0}\n");
            meta.Append("  spriteGenerateFallbackPhysicsShape: 0\n");
            meta.Append("  alphaUsage: 1\n");
            meta.Append("  alphaIsTransparency: 1\n");
            meta.Append("  textureType: 8\n");
            meta.Append("  textureShape: 1\n");
            meta.Append("  platformSettings:\n");
            meta.Append("  - serializedVersion: 4\n    buildTarget: DefaultTexturePlatform\n    maxTextureSize: 2048\n    resizeAlgorithm: 0\n    textureFormat: -1\n    textureCompression: 0\n    compressionQuality: 50\n    crunchedCompression: 0\n    allowsAlphaSplitting: 0\n    overridden: 0\n");
            meta.Append("  userData: ").Append(marker).Append("\n");
            meta.Append("  assetBundleName: \n");
            meta.Append("  assetBundleVariant: \n");
            File.WriteAllText(metaPath, meta.ToString());
            return true;
        }

        /// <summary>설정이 원하는 값과 다르면 바꾸고 true.</summary>
        private static bool ApplyImportSettings(TextureImporter ti, PixelSprite s)
        {
            var pivot = new Vector2(s.PivotX / (float)s.Width, s.PivotY / (float)s.Height);
            var settings = new TextureImporterSettings();
            ti.ReadTextureSettings(settings);
            bool ok = ti.textureType == TextureImporterType.Sprite
                      && ti.spriteImportMode == SpriteImportMode.Single
                      && Mathf.Approximately(ti.spritePixelsPerUnit, s.PixelsPerUnit)
                      && ti.filterMode == FilterMode.Point
                      && !ti.mipmapEnabled
                      && ti.textureCompression == TextureImporterCompression.Uncompressed
                      && settings.spriteAlignment == (int)SpriteAlignment.Custom
                      && settings.spritePivot == pivot
                      && settings.spriteMeshType == SpriteMeshType.FullRect;
            if (ok) return false;
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.spritePixelsPerUnit = s.PixelsPerUnit;
            ti.filterMode = FilterMode.Point;
            ti.mipmapEnabled = false;
            ti.alphaIsTransparency = true;
            ti.wrapMode = TextureWrapMode.Clamp;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.isReadable = false;
            ti.ReadTextureSettings(settings);
            settings.spriteAlignment = (int)SpriteAlignment.Custom;
            settings.spritePivot = pivot;
            // 작은 그림이라 모양 따라 자르는 메시(Tight)는 계산만 늘고 이득이 없다
            settings.spriteMeshType = SpriteMeshType.FullRect;
            ti.SetTextureSettings(settings);
            return true;
        }

        private static void BuildLibrary(List<PixelSprite> sprites)
        {
            var keys = new List<string>();
            var found = new List<Sprite>();
            var animKeys = new List<string>();
            var counts = new List<int>();
            var fps = new List<float>();
            foreach (var s in sprites)
            {
                var seen = new HashSet<string>();
                foreach (var f in s.Frames)
                {
                    keys.Add(f.Key);
                    found.Add(AssetDatabase.LoadAssetAtPath<Sprite>(SpritesFolder + "/" + f.Key + ".png"));
                    if (f.Animation == "-" || !seen.Add(f.Animation)) continue;
                    float v;
                    animKeys.Add(s.Name + "." + f.Animation);
                    counts.Add(s.CountOf(f.Animation));
                    fps.Add(s.Fps.TryGetValue(f.Animation, out v) ? v : 0f);
                }
            }
            var lib = AssetDatabase.LoadAssetAtPath<PixelArtLibrary>(LibraryPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<PixelArtLibrary>();
                AssetDatabase.CreateAsset(lib, LibraryPath);
            }
            lib.EditorFill(keys.ToArray(), found.ToArray(), animKeys.ToArray(), counts.ToArray(), fps.ToArray());
            // 옷장 색 바꾸기용 목동 원본 글(작은 글 두 개, 몇십 KB)
            var root = PixelArtSources.FindSourceRoot(Directory.GetCurrentDirectory());
            if (root != null)
                lib.EditorFillOutfit(File.ReadAllText(Path.Combine(root, "palette.txt")), File.ReadAllText(Path.Combine(root, OutfitPixels.SourceFile)));
            EditorUtility.SetDirty(lib);
        }

        private static void EnsureAtlas()
        {
            // 열거형 이름으로 비교: V2 켜짐 값이 버전에 따라 하나 이상이라 글자로 확인한다
            if (!EditorSettings.spritePackerMode.ToString().StartsWith("SpriteAtlasV2"))
            {
                Debug.LogWarning("Sprite Atlas V2가 꺼져 있어 아틀라스를 만들지 않았다. Edit(편집) → Project Settings(프로젝트 설정) → Editor(에디터) → Sprite Packer(스프라이트 패커)를 Sprite Atlas V2 - Enabled로 둔다.");
                return;
            }
            if (!File.Exists(AtlasPath))
            {
                var atlas = new SpriteAtlasAsset();
                atlas.Add(new Object[] { AssetDatabase.LoadAssetAtPath<Object>(SpritesFolder) });
                SpriteAtlasAsset.Save(atlas, AtlasPath);
                AssetDatabase.ImportAsset(AtlasPath, ImportAssetOptions.ForceSynchronousImport);
            }
            var imp = AssetImporter.GetAtPath(AtlasPath) as SpriteAtlasImporter;
            if (imp == null) return;
            // 여백 4px: 타일 사이 틈·번짐 방지 (작업 규칙 10번). 돌리기·빽빽이 넣기는 픽셀 그림을 일그러뜨려 끈다
            imp.packingSettings = new SpriteAtlasPackingSettings
            {
                blockOffset = 1,
                padding = 4,
                enableRotation = false,
                enableTightPacking = false,
            };
            imp.textureSettings = new SpriteAtlasTextureSettings
            {
                readable = false,
                generateMipMaps = false,
                sRGB = true,
                filterMode = FilterMode.Point,
                anisoLevel = 0,
            };
            var platform = imp.GetPlatformSettings("DefaultTexturePlatform");
            platform.maxTextureSize = 2048;
            platform.textureCompression = TextureImporterCompression.Uncompressed;
            platform.crunchedCompression = false;
            imp.SetPlatformSettings(platform);
            imp.includeInBuild = true;
            imp.SaveAndReimport();
        }
    }
}
