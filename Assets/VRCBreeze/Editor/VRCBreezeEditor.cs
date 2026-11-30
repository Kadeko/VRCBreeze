using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;

namespace VRCBreeze
{
    [CustomEditor(typeof(VRCBreezeCreator))]
    public sealed class VRCBreezeEditor : Editor
    {
        Texture2D header_mainTexture;
        Rect headerSection;
        float headerSize = 100f;
        bool showTranslators = false;
        bool showImportantComponents = false;

        List<Dictionary<string, string>> texts = new List<Dictionary<string, string>>();

        #region Styles
        private static GUIStyle DefaultButtonStyle => new GUIStyle(GUI.skin.button)
        {
            fontStyle = FontStyle.Normal,
            alignment = TextAnchor.MiddleCenter,
            richText = true,
            wordWrap = false,
            clipping = TextClipping.Clip,
        };
        private static GUIStyle DefaultHeaderStyle => new GUIStyle(GUI.skin.label)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            richText = true,
            wordWrap = false,
        };
        private static GUIStyle DefaultFoldoutStyle => new GUIStyle(EditorStyles.foldout)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            richText = true,
            wordWrap = false,
        };
        private static GUIStyle DefaultPopupStyle => new GUIStyle(EditorStyles.popup)
        {
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft,
            richText = true,
            wordWrap = false,
        };
        #endregion

        private void OnEnable()
        {
            header_mainTexture = Resources.Load<Texture2D>("VRCB_Header");
            texts = VRCBreezeLocalization.LoadAll();
        }

        public override void OnInspectorGUI()
        {
            VRCBreezeCreator creator = (VRCBreezeCreator)target;
            if (creator == null) return;

            var localized_texts = new Dictionary<string, string>();
            localized_texts = texts[creator.language];
            VRCBreezeLocalizationBridge.localized_texts = localized_texts;

            if (header_mainTexture != null)
            {
                headerSection.height = headerSize;
                headerSection.width = headerSize * 3.94f;
                headerSection.x = Screen.width / 2 - headerSection.width / 2;
                headerSection.y = 0;

                GUI.DrawTexture(headerSection, header_mainTexture);

                EditorGUILayout.Space(headerSection.height);
            }

            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField(localized_texts["_Created_By"], DefaultHeaderStyle);
            if (GUILayout.Button("Kadeko", DefaultButtonStyle))
                Application.OpenURL("https://x.com/kadeko_vrc");
            if (GUILayout.Button("InviaWaffles", DefaultButtonStyle))
                Application.OpenURL("https://x.com/InviaWaffles");
            if (GUILayout.Button("Vistanz", DefaultButtonStyle))
            {
                Application.OpenURL("https://www.github.com/JLChnToZ");
                Application.OpenURL("https://xtl.booth.pm/");
            }
            EditorGUILayout.EndHorizontal();

            showTranslators = EditorGUILayout.Foldout(showTranslators, localized_texts["_Translators"], true, DefaultFoldoutStyle);
            if (showTranslators)
            {
                EditorGUILayout.BeginHorizontal();
                if (GUILayout.Button("季葉chowchow", DefaultButtonStyle))
                    Application.OpenURL("https://x.com/chowchow0704");
                if (GUILayout.Button("Sora", DefaultButtonStyle))
                    Application.OpenURL("https://x.com/vrc_sora_");
                if (GUILayout.Button("ASCEND", DefaultButtonStyle))
                    Application.OpenURL("https://ascend.booth.pm/");
                if (GUILayout.Button("O_ru", DefaultButtonStyle))
                    Application.OpenURL("https://x.com/oru_milkyway");
                if (GUILayout.Button("Lyxie", DefaultButtonStyle))
                    Application.OpenURL("https://linktr.ee/itsLyxie");
                if (GUILayout.Button("Humi", DefaultButtonStyle))
                    Application.OpenURL("https://x.com/lovedbyhumi");
                EditorGUILayout.EndHorizontal();
            }

            EditorGUILayout.Space(15f);

            creator.language = EditorGUILayout.Popup(localized_texts["_Select_Language"], (int)creator.language, new[] { 0, 1, 2, 3, 4, 5 }.Select(i => texts[i]["_Languages"]).ToArray(), DefaultPopupStyle);

            EditorGUILayout.Space(15f);

            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button(localized_texts["_Help_Documentation"], DefaultButtonStyle))
                Application.OpenURL("https://github.com/Kadeko/VRCBreeze/");

            if (GUILayout.Button(localized_texts["_Quick_Setup"], DefaultButtonStyle))
            {
                VRCBreezeQuickSetup quickSetup = (VRCBreezeQuickSetup)EditorWindow.GetWindow(typeof(VRCBreezeQuickSetup), false, "VRCBreeze " + localized_texts["_Quick_Setup"]);
                if (quickSetup != null)
                {
                    quickSetup.serializedObject.Update();
                    quickSetup.VRCBreezePrefab = creator;
                    // quickSetup.RetrieveBones();
                    quickSetup.serializedObject.ApplyModifiedProperties();
                    quickSetup.rootVisualElement.Bind(quickSetup.serializedObject);
                }
            }
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.Space(15f);

            EditorGUILayout.LabelField(localized_texts["_Wind_Settings"], DefaultHeaderStyle);

            var windAnchor = serializedObject.FindProperty("windAnchor");
            EditorGUILayout.PropertyField(windAnchor, new GUIContent(localized_texts["windAnchor"]));

            var windSpeed = serializedObject.FindProperty("windSpeed");
            EditorGUILayout.PropertyField(windSpeed, new GUIContent(localized_texts["_Wind_Speed"]));

            var windPattern = serializedObject.FindProperty("windPattern");
            EditorGUILayout.PropertyField(windPattern, new GUIContent(localized_texts["_Wind_Pattern"]));

            var tangentMode = serializedObject.FindProperty("tangentMode");
            EditorGUILayout.PropertyField(tangentMode, new GUIContent(localized_texts["_Tangent_Mode"]));

            var moveBonesAtRandomTime = serializedObject.FindProperty("moveBonesAtRandomTime");
            EditorGUILayout.PropertyField(moveBonesAtRandomTime, new GUIContent(localized_texts["_Moving_Bones_At_Random_Time"]));

            if (moveBonesAtRandomTime.boolValue)
            {
                var randomRange = serializedObject.FindProperty("randomRange");
                EditorGUILayout.PropertyField(randomRange, new GUIContent(localized_texts["_Random_Range"]));
            }

            EditorGUILayout.Space(15f);
            EditorGUILayout.LabelField(localized_texts["_Avatar_Bones"], DefaultHeaderStyle);

            var bones = serializedObject.FindProperty("bones");
            EditorGUILayout.PropertyField(bones, new GUIContent(localized_texts["_Bones"]), true);

            EditorGUILayout.Space(15f);
            EditorGUILayout.LabelField(localized_texts["_Custom_Animations"], DefaultHeaderStyle);

            var useCustomAnimations = serializedObject.FindProperty("useCustomAnimations");
            EditorGUILayout.PropertyField(useCustomAnimations, new GUIContent(localized_texts["_Use_Custom_Animations"]));
            if (useCustomAnimations.boolValue)
            {
                var breezeLeft = serializedObject.FindProperty("breezeLeft");
                EditorGUILayout.PropertyField(breezeLeft);

                var breezeRight = serializedObject.FindProperty("breezeRight");
                EditorGUILayout.PropertyField(breezeRight);

                var breezeForward = serializedObject.FindProperty("breezeForward");
                EditorGUILayout.PropertyField(breezeForward);

                var breezeBackward = serializedObject.FindProperty("breezeBackward");
                EditorGUILayout.PropertyField(breezeBackward);

                EditorGUILayout.Space(5f);
                EditorGUILayout.HelpBox(localized_texts["_Custom_Animation_Info"], MessageType.Info);
            }

            EditorGUILayout.Space(15f);
            EditorGUILayout.LabelField(localized_texts["_Debug"], DefaultHeaderStyle);

            var enableGizmos = serializedObject.FindProperty("enableGizmos");
            EditorGUILayout.PropertyField(enableGizmos, new GUIContent(localized_texts["_Enable_Gizmos"]));

            var writeDefaults = serializedObject.FindProperty("enableAutomaticWriteDefaults");
            EditorGUILayout.PropertyField(writeDefaults, new GUIContent(localized_texts["_Enable_Auto_Write_Defaults"]));

            EditorGUILayout.Space(5f);
            EditorGUILayout.HelpBox(localized_texts["_Write_Defaults_Info"], MessageType.Info);

            EditorGUILayout.Space(15f);
            var rotationConstraint = serializedObject.FindProperty("rotationConstraint");
            var sourceAnimatorController = serializedObject.FindProperty("sourceAnimatorController");
            //var expressionsMenu = serializedObject.FindProperty("expressionsMenu");
            showImportantComponents = EditorGUILayout.Foldout(showImportantComponents, localized_texts["_Important_Components"], true, DefaultFoldoutStyle);
            if (showImportantComponents)
            {
                EditorGUILayout.PropertyField(rotationConstraint, new GUIContent(localized_texts["_Rotation_Constraint"]));
                EditorGUILayout.PropertyField(sourceAnimatorController, new GUIContent(localized_texts["_Animator_Controller"]));
                //EditorGUILayout.PropertyField(expressionsMenu, new GUIContent(localized_texts["_Expressions_Menu"]));
            }

            EditorGUILayout.Space(15f);
            EditorGUILayout.LabelField(localized_texts["_Review_Any_Alerts"], DefaultHeaderStyle);

            bool errFound = false;

            if (windAnchor.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox(localized_texts["_Error_Wind_Anchor"], MessageType.Error);
                errFound = true;
            }

            if (windSpeed.floatValue <= 0f)
            {
                EditorGUILayout.HelpBox(localized_texts["_Error_Wind_Speed"], MessageType.Error);
                errFound = true;
            }

            if (bones.arraySize == 0)
            {
                EditorGUILayout.HelpBox(localized_texts["_Error_Bones"], MessageType.Error);
                errFound = true;
            }

            if (rotationConstraint.objectReferenceValue == null || sourceAnimatorController.objectReferenceValue == null)
            {
                EditorGUILayout.HelpBox(localized_texts["_Error_Components"], MessageType.Error);
                errFound = true;
            }

            if (!errFound)
            {
                EditorGUILayout.HelpBox(localized_texts["_No_Issues"], MessageType.Info);
            }

            serializedObject.ApplyModifiedProperties();
            //DrawDefaultInspector();
        }
    }
}