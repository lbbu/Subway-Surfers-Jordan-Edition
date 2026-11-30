using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace WorldBend.EditorTools
{
    public sealed class WorldBendMaterialConverterWindow : EditorWindow
    {
        private const string MenuPath = "Tools/World Bend/Material Converter";
        private const string DefaultShaderAssetPath = "Assets/Shader Graph/World Bend/JordanRoadBendLit.shadergraph";
        private const string DefaultShaderName = "Shader Graphs/JordanRoadBendLit";
        private const string CopySuffix = "_WorldBend";

        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static readonly int AlbedoMapId = Shader.PropertyToID("_AlbedoMap");
        private static readonly int AlbedoId = Shader.PropertyToID("_Albedo");
        private static readonly int DiffuseMapId = Shader.PropertyToID("_DiffuseMap");

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int TintColorId = Shader.PropertyToID("_TintColor");

        private static readonly int BumpMapId = Shader.PropertyToID("_BumpMap");
        private static readonly int NormalMapId = Shader.PropertyToID("_NormalMap");
        private static readonly int BumpScaleId = Shader.PropertyToID("_BumpScale");
        private static readonly int NormalScaleId = Shader.PropertyToID("_NormalScale");

        private static readonly int MetallicGlossMapId = Shader.PropertyToID("_MetallicGlossMap");
        private static readonly int MetallicMapId = Shader.PropertyToID("_MetallicMap");
        private static readonly int MetallicId = Shader.PropertyToID("_Metallic");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");
        private static readonly int GlossinessId = Shader.PropertyToID("_Glossiness");
        private static readonly int GlossMapScaleId = Shader.PropertyToID("_GlossMapScale");

        private static readonly int OcclusionMapId = Shader.PropertyToID("_OcclusionMap");
        private static readonly int OcclusionStrengthId = Shader.PropertyToID("_OcclusionStrength");

        private static readonly int EmissionMapId = Shader.PropertyToID("_EmissionMap");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");

        private static readonly int[] BaseMapCandidates = { BaseMapId, MainTexId, AlbedoMapId, AlbedoId, DiffuseMapId };
        private static readonly int[] BaseColorCandidates = { BaseColorId, ColorId, TintColorId };
        private static readonly int[] NormalMapCandidates = { BumpMapId, NormalMapId };
        private static readonly int[] BumpScaleCandidates = { BumpScaleId, NormalScaleId };
        private static readonly int[] MetallicMapCandidates = { MetallicGlossMapId, MetallicMapId };

        private enum ConversionMode
        {
            ConvertInPlace = 0,
            CreateNewCopy = 1
        }

        [SerializeField] private Shader targetShader;
        [SerializeField] private ConversionMode conversionMode = ConversionMode.CreateNewCopy;
        [SerializeField] private List<Material> sourceMaterials = new();

        private SerializedObject serializedWindow;
        private SerializedProperty targetShaderProp;
        private SerializedProperty sourceMaterialsProp;
        private Vector2 scrollPosition;
        private string lastResultMessage;
        private MessageType lastResultType = MessageType.None;

        private GUIStyle dropAreaStyle;
        private GUIStyle headerStyle;

        [MenuItem(MenuPath)]
        public static void ShowWindow()
        {
            var window = GetWindow<WorldBendMaterialConverterWindow>("World Bend Converter");
            window.minSize = new Vector2(400f, 360f);
            window.Show();
        }

        private void OnEnable()
        {
            serializedWindow = new SerializedObject(this);
            targetShaderProp = serializedWindow.FindProperty(nameof(targetShader));
            sourceMaterialsProp = serializedWindow.FindProperty(nameof(sourceMaterials));

            if (targetShader == null)
            {
                targetShader = ResolveDefaultShader();
            }
        }

        private void EnsureStyles()
        {
            if (dropAreaStyle == null)
            {
                dropAreaStyle = new GUIStyle(EditorStyles.helpBox)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontStyle = FontStyle.Bold,
                    wordWrap = true,
                    padding = new RectOffset(10, 10, 14, 14)
                };
            }

            if (headerStyle == null)
            {
                headerStyle = new GUIStyle(EditorStyles.boldLabel)
                {
                    fontSize = 13
                };
            }
        }

        private void OnGUI()
        {
            EnsureStyles();
            serializedWindow.Update();

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("World Bend Material Converter", headerStyle);
            EditorGUILayout.LabelField(
                "Converts Materials to JordanRoadBendLit and transfers matching textures & surface properties.",
                EditorStyles.wordWrappedMiniLabel);

            EditorGUILayout.Space(8f);
            DrawTargetShaderSection();

            EditorGUILayout.Space(8f);
            DrawConversionModeSection();

            EditorGUILayout.Space(8f);
            DrawMaterialsSection();

            serializedWindow.ApplyModifiedProperties();

            EditorGUILayout.Space(8f);
            DrawConvertButton();

            if (!string.IsNullOrEmpty(lastResultMessage))
            {
                EditorGUILayout.Space(6f);
                EditorGUILayout.HelpBox(lastResultMessage, lastResultType);
            }
        }

        private void DrawTargetShaderSection()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Target Shader", EditorStyles.boldLabel);

                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.PropertyField(targetShaderProp, GUIContent.none);
                    if (GUILayout.Button("Default", GUILayout.Width(64f)))
                    {
                        targetShaderProp.objectReferenceValue = ResolveDefaultShader();
                    }
                }

                var currentShader = targetShaderProp.objectReferenceValue as Shader;
                if (currentShader == null)
                {
                    EditorGUILayout.HelpBox(
                        $"Could not find target shader at '{DefaultShaderAssetPath}' or '{DefaultShaderName}'. Assign it manually.",
                        MessageType.Error);
                }
                else
                {
                    EditorGUILayout.LabelField($"Shader: {currentShader.name}", EditorStyles.miniLabel);
                }
            }
        }

        private void DrawConversionModeSection()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                EditorGUILayout.LabelField("Conversion Mode", EditorStyles.boldLabel);

                string[] modeLabels = { "Convert In-Place", "Create New Copy (_WorldBend)" };
                conversionMode = (ConversionMode)GUILayout.Toolbar((int)conversionMode, modeLabels);

                string description = conversionMode == ConversionMode.ConvertInPlace
                    ? "Modifies each assigned Material asset directly (supports Undo). Read-only sub-assets (e.g. inside FBX models) will be skipped."
                    : $"Creates a new Material copy next to each original asset with the '{CopySuffix}' suffix, leaving the original untouched.";

                EditorGUILayout.LabelField(description, EditorStyles.wordWrappedMiniLabel);
            }
        }

        private void DrawMaterialsSection()
        {
            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUILayout.LabelField($"Materials ({CountValidMaterials()})", EditorStyles.boldLabel);

                    if (GUILayout.Button("Load Selected", GUILayout.Width(105f)))
                    {
                        LoadSelectedMaterials();
                    }

                    using (new EditorGUI.DisabledScope(sourceMaterials.Count == 0))
                    {
                        if (GUILayout.Button("Clear", GUILayout.Width(58f)))
                        {
                            Undo.RecordObject(this, "Clear Materials List");
                            sourceMaterials.Clear();
                            serializedWindow.Update();
                        }
                    }
                }

                DrawDragAndDropArea();

                EditorGUILayout.Space(4f);
                using (var scroll = new EditorGUILayout.ScrollViewScope(scrollPosition, GUILayout.ExpandHeight(true)))
                {
                    scrollPosition = scroll.scrollPosition;
                    EditorGUILayout.PropertyField(sourceMaterialsProp, new GUIContent("Source Materials"), true);
                }
            }
        }

        private void DrawDragAndDropArea()
        {
            Rect dropRect = GUILayoutUtility.GetRect(0f, 44f, GUILayout.ExpandWidth(true));
            GUI.Box(dropRect, "Drag & Drop Materials (or Folders) Here", dropAreaStyle);

            Event evt = Event.current;
            if (!dropRect.Contains(evt.mousePosition))
            {
                return;
            }

            if (evt.type == EventType.DragUpdated || evt.type == EventType.DragPerform)
            {
                DragAndDrop.visualMode = DragAndDropVisualMode.Copy;

                if (evt.type == EventType.DragPerform)
                {
                    DragAndDrop.AcceptDrag();
                    AddMaterialsFromObjects(DragAndDrop.objectReferences);
                }

                evt.Use();
            }
        }

        private void DrawConvertButton()
        {
            Shader resolvedShader = targetShader != null ? targetShader : ResolveDefaultShader();
            int validCount = CountValidMaterials();
            bool canConvert = resolvedShader != null && validCount > 0;

            using (new EditorGUI.DisabledScope(!canConvert))
            {
                string buttonText = validCount > 1
                    ? $"Convert {validCount} Materials"
                    : "Convert Material";

                if (GUILayout.Button(buttonText, GUILayout.Height(34f)))
                {
                    ConvertAssignedMaterials(resolvedShader);
                }
            }
        }

        private void LoadSelectedMaterials()
        {
            Material[] selected = Selection.GetFiltered<Material>(SelectionMode.DeepAssets);
            if (selected == null || selected.Length == 0)
            {
                lastResultMessage = "No Material assets found in the current Project selection.";
                lastResultType = MessageType.Info;
                return;
            }

            int added = AddUniqueMaterials(selected);
            lastResultMessage = added > 0
                ? $"Added {added} material(s) from selection."
                : "All selected materials are already in the list.";
            lastResultType = MessageType.Info;
        }

        private void AddMaterialsFromObjects(UnityEngine.Object[] objects)
        {
            if (objects == null || objects.Length == 0)
            {
                return;
            }

            var found = new List<Material>();
            foreach (UnityEngine.Object obj in objects)
            {
                if (obj is Material mat)
                {
                    found.Add(mat);
                    continue;
                }

                string path = AssetDatabase.GetAssetPath(obj);
                if (!string.IsNullOrEmpty(path) && AssetDatabase.IsValidFolder(path))
                {
                    string[] guids = AssetDatabase.FindAssets("t:Material", new[] { path });
                    foreach (string guid in guids)
                    {
                        string assetPath = AssetDatabase.GUIDToAssetPath(guid);
                        var folderMat = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
                        if (folderMat != null)
                        {
                            found.Add(folderMat);
                        }
                    }
                }
            }

            int added = AddUniqueMaterials(found);
            if (added > 0)
            {
                lastResultMessage = $"Added {added} material(s).";
                lastResultType = MessageType.Info;
            }
        }

        private int AddUniqueMaterials(IEnumerable<Material> candidates)
        {
            Undo.RecordObject(this, "Add Materials to Converter");

            var existing = new HashSet<Material>(sourceMaterials);
            int added = 0;

            foreach (Material mat in candidates)
            {
                if (mat != null && existing.Add(mat))
                {
                    sourceMaterials.Add(mat);
                    added++;
                }
            }

            if (added > 0)
            {
                serializedWindow.Update();
                Repaint();
            }

            return added;
        }

        private int CountValidMaterials()
        {
            var unique = new HashSet<Material>();
            foreach (Material mat in sourceMaterials)
            {
                if (mat != null)
                {
                    unique.Add(mat);
                }
            }

            return unique.Count;
        }

        private void ConvertAssignedMaterials(Shader shader)
        {
            if (shader == null)
            {
                lastResultMessage = "Target World Bend shader could not be loaded.";
                lastResultType = MessageType.Error;
                Debug.LogError($"[WorldBendMaterialConverter] {lastResultMessage}");
                return;
            }

            var uniqueMaterials = new List<Material>();
            var seen = new HashSet<Material>();
            foreach (Material mat in sourceMaterials)
            {
                if (mat != null && seen.Add(mat))
                {
                    uniqueMaterials.Add(mat);
                }
            }

            if (uniqueMaterials.Count == 0)
            {
                lastResultMessage = "Assign at least one valid Material before converting.";
                lastResultType = MessageType.Warning;
                return;
            }

            int convertedCount = 0;
            int skippedCount = 0;
            Material firstCreatedAsset = null;
            var logBuilder = new StringBuilder();
            logBuilder.AppendLine($"[WorldBendMaterialConverter] Mode: {conversionMode} | Target Shader: {shader.name}");

            try
            {
                AssetDatabase.StartAssetEditing();

                foreach (Material source in uniqueMaterials)
                {
                    ConversionOutcome outcome = ConvertMaterial(source, shader, conversionMode);
                    if (outcome.Success)
                    {
                        convertedCount++;
                        if (firstCreatedAsset == null && conversionMode == ConversionMode.CreateNewCopy)
                        {
                            firstCreatedAsset = outcome.ResultMaterial;
                        }
                        logBuilder.AppendLine($"  + {outcome.Summary}");
                    }
                    else
                    {
                        skippedCount++;
                        logBuilder.AppendLine($"  - Skipped '{source.name}': {outcome.Summary}");
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            if (conversionMode == ConversionMode.CreateNewCopy && convertedCount > 0)
            {
                AssetDatabase.Refresh();
                if (firstCreatedAsset != null)
                {
                    EditorGUIUtility.PingObject(firstCreatedAsset);
                }
            }

            logBuilder.AppendLine($"Summary: {convertedCount} converted, {skippedCount} skipped.");

            if (skippedCount > 0 && convertedCount == 0)
            {
                Debug.LogWarning(logBuilder.ToString());
                lastResultType = MessageType.Warning;
            }
            else
            {
                Debug.Log(logBuilder.ToString());
                lastResultType = skippedCount > 0 ? MessageType.Warning : MessageType.Info;
            }

            lastResultMessage = $"Converted {convertedCount} material(s)" +
                                (skippedCount > 0 ? $" ({skippedCount} skipped — see Console for details)." : ".");
        }

        private static ConversionOutcome ConvertMaterial(Material source, Shader targetShader, ConversionMode mode)
        {
            if (source == null)
            {
                return ConversionOutcome.Fail("Material reference was null.");
            }

            string sourcePath = AssetDatabase.GetAssetPath(source);
            bool isEditableMatAsset = !string.IsNullOrEmpty(sourcePath) &&
                                      sourcePath.EndsWith(".mat", StringComparison.OrdinalIgnoreCase) &&
                                      AssetDatabase.IsMainAsset(source);

            if (mode == ConversionMode.ConvertInPlace && !isEditableMatAsset)
            {
                return ConversionOutcome.Fail(
                    $"Not a standalone .mat asset ('{sourcePath}'). Use 'Create New Copy' mode instead.");
            }

            SourceMaterialSnapshot snapshot = CaptureSourceProperties(source);

            Material destination;
            string destinationPath;

            if (mode == ConversionMode.ConvertInPlace)
            {
                Undo.RecordObject(source, "Convert Material to World Bend");
                source.shader = targetShader;
                destination = source;
                destinationPath = sourcePath;
            }
            else
            {
                destinationPath = BuildCopyAssetPath(source, sourcePath);
                destination = new Material(targetShader)
                {
                    name = Path.GetFileNameWithoutExtension(destinationPath)
                };
            }

            var appliedProperties = new List<string>();
            ApplySnapshotToTarget(destination, snapshot, appliedProperties);

            destination.enableInstancing = snapshot.EnableInstancing;
            destination.doubleSidedGI = snapshot.DoubleSidedGI;

            if (mode == ConversionMode.CreateNewCopy)
            {
                AssetDatabase.CreateAsset(destination, destinationPath);
                Undo.RegisterCreatedObjectUndo(destination, "Create World Bend Material Copy");
            }

            EditorUtility.SetDirty(destination);

            string propsSummary = appliedProperties.Count > 0
                ? string.Join(", ", appliedProperties)
                : "shader only";

            string summary = mode == ConversionMode.ConvertInPlace
                ? $"Converted '{source.name}' in-place ({propsSummary})"
                : $"Created '{destinationPath}' from '{source.name}' ({propsSummary})";

            return ConversionOutcome.Ok(destination, summary);
        }

        private static SourceMaterialSnapshot CaptureSourceProperties(Material source)
        {
            var snapshot = new SourceMaterialSnapshot
            {
                EnableInstancing = source.enableInstancing,
                DoubleSidedGI = source.doubleSidedGI
            };

            // Base Map + Tiling / Offset
            if (TryGetTextureProperty(source, BaseMapCandidates, out Texture baseMap, out Vector2 baseScale, out Vector2 baseOffset))
            {
                snapshot.HasBaseMap = true;
                snapshot.BaseMap = baseMap;
                snapshot.BaseScale = baseScale;
                snapshot.BaseOffset = baseOffset;
            }

            // Base Color
            if (TryGetColorProperty(source, BaseColorCandidates, out Color baseColor))
            {
                snapshot.HasBaseColor = true;
                snapshot.BaseColor = baseColor;
            }

            // Normal Map & Bump Scale
            if (TryGetTextureProperty(source, NormalMapCandidates, out Texture normalMap, out _, out _))
            {
                snapshot.HasNormalMap = true;
                snapshot.NormalMap = normalMap;
            }

            if (TryGetFloatProperty(source, BumpScaleCandidates, out float bumpScale))
            {
                snapshot.HasBumpScale = true;
                snapshot.BumpScale = bumpScale;
            }

            // Metallic Map & Values
            if (TryGetTextureProperty(source, MetallicMapCandidates, out Texture metallicMap, out _, out _))
            {
                snapshot.HasMetallicMap = true;
                snapshot.MetallicMap = metallicMap;
            }

            if (source.HasProperty(MetallicId))
            {
                snapshot.HasMetallic = true;
                snapshot.Metallic = source.GetFloat(MetallicId);
            }

            // Smoothness / Glossiness (Standard uses _GlossMapScale when metallic/gloss map is bound)
            if (source.HasProperty(SmoothnessId))
            {
                snapshot.HasSmoothness = true;
                snapshot.Smoothness = source.GetFloat(SmoothnessId);
            }
            else if (snapshot.MetallicMap != null && source.HasProperty(GlossMapScaleId))
            {
                snapshot.HasSmoothness = true;
                snapshot.Smoothness = source.GetFloat(GlossMapScaleId);
            }
            else if (source.HasProperty(GlossinessId))
            {
                snapshot.HasSmoothness = true;
                snapshot.Smoothness = source.GetFloat(GlossinessId);
            }

            // Occlusion
            if (source.HasProperty(OcclusionMapId))
            {
                snapshot.HasOcclusionMap = true;
                snapshot.OcclusionMap = source.GetTexture(OcclusionMapId);
            }

            if (source.HasProperty(OcclusionStrengthId))
            {
                snapshot.HasOcclusionStrength = true;
                snapshot.OcclusionStrength = source.GetFloat(OcclusionStrengthId);
            }

            // Emission
            bool hasEmissionColor = source.HasProperty(EmissionColorId);
            bool hasEmissionMap = source.HasProperty(EmissionMapId);

            if (hasEmissionColor || hasEmissionMap)
            {
                Color emissionColor = hasEmissionColor ? source.GetColor(EmissionColorId) : Color.black;
                Texture emissionMap = hasEmissionMap ? source.GetTexture(EmissionMapId) : null;

                bool usesEmissionKeyword = ShaderUsesEmissionKeyword(source.shader);
                bool emissionActive = usesEmissionKeyword
                    ? source.IsKeywordEnabled("_EMISSION")
                    : (emissionColor.maxColorComponent > 0f || emissionMap != null);

                snapshot.HasEmission = true;
                snapshot.EmissionEnabled = emissionActive;
                snapshot.EmissionColor = emissionActive ? emissionColor : Color.black;
                snapshot.EmissionMap = emissionActive ? emissionMap : null;
            }

            return snapshot;
        }

        private static void ApplySnapshotToTarget(
            Material target,
            SourceMaterialSnapshot snapshot,
            List<string> appliedProperties)
        {
            // Base Map + Tiling & Offset
            if (snapshot.HasBaseMap)
            {
                int targetBaseMapId = FindFirstProperty(target, BaseMapId, MainTexId);
                if (targetBaseMapId != 0)
                {
                    target.SetTexture(targetBaseMapId, snapshot.BaseMap);
                    target.SetTextureScale(targetBaseMapId, snapshot.BaseScale);
                    target.SetTextureOffset(targetBaseMapId, snapshot.BaseOffset);
                    appliedProperties.Add(snapshot.BaseMap != null ? "BaseMap+ST" : "BaseMapST");
                }
            }

            // Base Color
            if (snapshot.HasBaseColor)
            {
                int targetBaseColorId = FindFirstProperty(target, BaseColorId, ColorId);
                if (targetBaseColorId != 0)
                {
                    target.SetColor(targetBaseColorId, snapshot.BaseColor);
                    appliedProperties.Add("BaseColor");
                }
            }

            // Normal Map & Bump Scale
            if (snapshot.HasNormalMap)
            {
                int targetNormalMapId = FindFirstProperty(target, BumpMapId, NormalMapId);
                if (targetNormalMapId != 0)
                {
                    target.SetTexture(targetNormalMapId, snapshot.NormalMap);
                    SetKeywordIfValid(target, "_NORMALMAP", snapshot.NormalMap != null);
                    appliedProperties.Add("NormalMap");
                }
            }

            if (snapshot.HasBumpScale)
            {
                int targetBumpScaleId = FindFirstProperty(target, BumpScaleId, NormalScaleId);
                if (targetBumpScaleId != 0)
                {
                    target.SetFloat(targetBumpScaleId, snapshot.BumpScale);
                    appliedProperties.Add("BumpScale");
                }
            }

            // Metallic Map & Float
            if (snapshot.HasMetallicMap)
            {
                int targetMetallicMapId = FindFirstProperty(target, MetallicGlossMapId, MetallicMapId);
                if (targetMetallicMapId != 0)
                {
                    target.SetTexture(targetMetallicMapId, snapshot.MetallicMap);
                    SetKeywordIfValid(target, "_METALLICSPECGLOSSMAP", snapshot.MetallicMap != null);
                    SetKeywordIfValid(target, "_METALLICGLOSSMAP", snapshot.MetallicMap != null);
                    appliedProperties.Add("MetallicMap");
                }
            }

            if (snapshot.HasMetallic && target.HasProperty(MetallicId))
            {
                target.SetFloat(MetallicId, snapshot.Metallic);
                appliedProperties.Add("Metallic");
            }

            // Smoothness
            if (snapshot.HasSmoothness)
            {
                int targetSmoothnessId = FindFirstProperty(target, SmoothnessId, GlossinessId);
                if (targetSmoothnessId != 0)
                {
                    target.SetFloat(targetSmoothnessId, snapshot.Smoothness);
                    appliedProperties.Add("Smoothness");
                }
            }

            // Occlusion
            if (snapshot.HasOcclusionMap && target.HasProperty(OcclusionMapId))
            {
                target.SetTexture(OcclusionMapId, snapshot.OcclusionMap);
                SetKeywordIfValid(target, "_OCCLUSIONMAP", snapshot.OcclusionMap != null);
                appliedProperties.Add("OcclusionMap");
            }

            if (snapshot.HasOcclusionStrength && target.HasProperty(OcclusionStrengthId))
            {
                target.SetFloat(OcclusionStrengthId, snapshot.OcclusionStrength);
                appliedProperties.Add("OcclusionStrength");
            }

            // Emission
            if (snapshot.HasEmission)
            {
                bool appliedAnyEmission = false;

                if (target.HasProperty(EmissionMapId))
                {
                    target.SetTexture(EmissionMapId, snapshot.EmissionMap);
                    appliedAnyEmission = true;
                }

                if (target.HasProperty(EmissionColorId))
                {
                    target.SetColor(EmissionColorId, snapshot.EmissionColor);
                    appliedAnyEmission = true;
                }

                if (appliedAnyEmission)
                {
                    SetKeywordIfValid(target, "_EMISSION", snapshot.EmissionEnabled);
                    appliedProperties.Add(snapshot.EmissionEnabled ? "Emission(On)" : "Emission(Off)");
                }
            }
        }

        private static bool TryGetTextureProperty(
            Material material,
            int[] propertyIds,
            out Texture texture,
            out Vector2 scale,
            out Vector2 offset)
        {
            texture = null;
            scale = Vector2.one;
            offset = Vector2.zero;

            int fallbackPropertyId = 0;

            foreach (int id in propertyIds)
            {
                if (!material.HasProperty(id))
                {
                    continue;
                }

                if (fallbackPropertyId == 0)
                {
                    fallbackPropertyId = id;
                }

                Texture candidate = material.GetTexture(id);
                if (candidate != null)
                {
                    texture = candidate;
                    scale = material.GetTextureScale(id);
                    offset = material.GetTextureOffset(id);
                    return true;
                }
            }

            if (fallbackPropertyId != 0)
            {
                scale = material.GetTextureScale(fallbackPropertyId);
                offset = material.GetTextureOffset(fallbackPropertyId);
                return true;
            }

            return false;
        }

        private static bool TryGetColorProperty(Material material, int[] propertyIds, out Color color)
        {
            foreach (int id in propertyIds)
            {
                if (material.HasProperty(id))
                {
                    color = material.GetColor(id);
                    return true;
                }
            }

            color = Color.white;
            return false;
        }

        private static bool TryGetFloatProperty(Material material, int[] propertyIds, out float value)
        {
            foreach (int id in propertyIds)
            {
                if (material.HasProperty(id))
                {
                    value = material.GetFloat(id);
                    return true;
                }
            }

            value = 0f;
            return false;
        }

        private static int FindFirstProperty(Material material, params int[] propertyIds)
        {
            foreach (int id in propertyIds)
            {
                if (material.HasProperty(id))
                {
                    return id;
                }
            }

            return 0;
        }

        private static bool ShaderUsesEmissionKeyword(Shader shader)
        {
            if (shader == null)
            {
                return false;
            }

            LocalKeyword keyword = shader.keywordSpace.FindKeyword("_EMISSION");
            return keyword.isValid;
        }

        private static void SetKeywordIfValid(Material material, string keywordName, bool enabled)
        {
            if (material == null || material.shader == null)
            {
                return;
            }

            LocalKeyword keyword = material.shader.keywordSpace.FindKeyword(keywordName);
            if (keyword.isValid)
            {
                material.SetKeyword(keyword, enabled);
            }
        }

        private static string BuildCopyAssetPath(Material source, string sourcePath)
        {
            string directory = !string.IsNullOrEmpty(sourcePath)
                ? Path.GetDirectoryName(sourcePath)?.Replace('\\', '/')
                : "Assets";

            if (string.IsNullOrEmpty(directory))
            {
                directory = "Assets";
            }

            string baseName = !string.IsNullOrEmpty(source.name) ? source.name : "Material";
            foreach (char invalid in Path.GetInvalidFileNameChars())
            {
                baseName = baseName.Replace(invalid, '_');
            }

            string candidateName = baseName.EndsWith(CopySuffix, StringComparison.OrdinalIgnoreCase)
                ? baseName
                : baseName + CopySuffix;

            string candidatePath = $"{directory}/{candidateName}.mat";
            return AssetDatabase.GenerateUniqueAssetPath(candidatePath);
        }

        private static Shader ResolveDefaultShader()
        {
            Shader shader = AssetDatabase.LoadAssetAtPath<Shader>(DefaultShaderAssetPath);
            if (shader != null)
            {
                return shader;
            }

            shader = Shader.Find(DefaultShaderName);
            if (shader != null)
            {
                return shader;
            }

            return Shader.Find("JordanRoadBendLit");
        }

        private struct SourceMaterialSnapshot
        {
            public bool EnableInstancing;
            public bool DoubleSidedGI;

            public bool HasBaseMap;
            public Texture BaseMap;
            public Vector2 BaseScale;
            public Vector2 BaseOffset;

            public bool HasBaseColor;
            public Color BaseColor;

            public bool HasNormalMap;
            public Texture NormalMap;

            public bool HasBumpScale;
            public float BumpScale;

            public bool HasMetallicMap;
            public Texture MetallicMap;

            public bool HasMetallic;
            public float Metallic;

            public bool HasSmoothness;
            public float Smoothness;

            public bool HasOcclusionMap;
            public Texture OcclusionMap;

            public bool HasOcclusionStrength;
            public float OcclusionStrength;

            public bool HasEmission;
            public bool EmissionEnabled;
            public Texture EmissionMap;
            public Color EmissionColor;
        }

        private readonly struct ConversionOutcome
        {
            public readonly bool Success;
            public readonly Material ResultMaterial;
            public readonly string Summary;

            private ConversionOutcome(bool success, Material resultMaterial, string summary)
            {
                Success = success;
                ResultMaterial = resultMaterial;
                Summary = summary;
            }

            public static ConversionOutcome Ok(Material resultMaterial, string summary) =>
                new(true, resultMaterial, summary);

            public static ConversionOutcome Fail(string reason) =>
                new(false, null, reason);
        }
    }
}
