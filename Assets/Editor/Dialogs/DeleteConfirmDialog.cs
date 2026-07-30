using System;
using UnityEditor;
using UnityEngine;

namespace Thisaislan.ScriptInsights.Editor.Dialogs
{
    public class DeleteConfirmDialog : EditorWindow
    {
        private static readonly Vector2 WindowSize = new Vector2(340, 165);

        private const string WindowTitle = "Delete Script";
        private const string ConfirmButtonText = "Delete";
        private const string CancelButtonText = "Cancel";
        private const string WarningMessage = "Are you sure you want to delete this script?";
        private const string IrreversibleWarning = "This action cannot be undone.";
        private const string WarnIconName = "console.warnicon";

        private const float SideMargin = 14f;
        private const float TopMargin = 14f;
        private const float IconTextSpacing = 8f;
        private const float NameSpacing = 8f;
        private const float WarningSpacing = 6f;
        private const float SeparatorSpacing = 10f;
        private const float ButtonWidth = 90f;
        private const float ButtonHeight = 28f;
        private const float IconSize = 24f;
        private const float IconTopOffset = 2f;
        private const float ScriptNameIndent = 4f;
        private const float WarningIndentOffset = 4f;
        private const float SeparatorHeight = 1f;
        private const float BottomPadding = 20f;
        private const float ButtonGap = 6f;

        private static readonly Color SeparatorColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

        private string scriptName = "";
        private Action onConfirm;

        public static void ShowDialog(string scriptName, Action confirmCallback)
        {
            DeleteConfirmDialog window = CreateInstance<DeleteConfirmDialog>();
            window.scriptName = scriptName;
            window.onConfirm = confirmCallback;

            window.titleContent = new GUIContent(WindowTitle);
            window.minSize = WindowSize;
            window.maxSize = WindowSize;

            EditorWindow parent = focusedWindow ?? mouseOverWindow;

            if (parent != null)
            {
                Rect pos = parent.position;
                window.position = new Rect(
                    pos.x + (pos.width - WindowSize.x) / 2f,
                    pos.y + (pos.height - WindowSize.y) / 2f,
                    WindowSize.x,
                    WindowSize.y
                );
            }

            window.ShowModalUtility();
            window.Focus();
        }

        private void OnGUI()
        {
            HandleKeyboard();

            GUILayout.BeginVertical();
            GUILayout.Space(TopMargin);

            DrawWarningIcon();
            DrawScriptName();
            DrawWarningMessage();

            GUILayout.FlexibleSpace();

            DrawSeparator();

            DrawButtons();
            GUILayout.Space(BottomPadding);
            GUILayout.EndVertical();
        }

        private void DrawWarningIcon()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(SideMargin);

            GUIContent icon = EditorGUIUtility.IconContent(WarnIconName);
            GUILayout.Label(icon, GUILayout.Width(IconSize), GUILayout.Height(IconSize));

            GUILayout.Space(IconTextSpacing);

            EditorGUILayout.BeginVertical();
            GUILayout.Space(IconTopOffset);
            EditorGUILayout.LabelField(WarningMessage, EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndVertical();

            GUILayout.Space(SideMargin);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawScriptName()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(SideMargin + IconSize + IconTextSpacing);
            GUILayout.Space(ScriptNameIndent);
            EditorGUILayout.LabelField(scriptName, EditorStyles.boldLabel);
            GUILayout.Space(SideMargin);
            EditorGUILayout.EndHorizontal();
        }

        private void DrawWarningMessage()
        {
            GUILayout.Space(NameSpacing);

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(SideMargin + IconSize + IconTextSpacing + WarningIndentOffset);

            using (new EditorGUI.DisabledGroupScope(true))
            {
                EditorGUILayout.LabelField(IrreversibleWarning, EditorStyles.miniLabel);
            }

            GUILayout.Space(SideMargin);
            EditorGUILayout.EndHorizontal();
            GUILayout.Space(WarningSpacing);
        }

        private void DrawSeparator()
        {
            Rect rect = EditorGUILayout.GetControlRect(false, SeparatorHeight);
            rect.x += SideMargin;
            rect.width -= SideMargin * 2;
            EditorGUI.DrawRect(rect, SeparatorColor);
            GUILayout.Space(SeparatorSpacing);
        }

        private void DrawButtons()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            DrawCancelButton();
            GUILayout.Space(ButtonGap);
            DrawConfirmButton();
            GUILayout.FlexibleSpace();
            EditorGUILayout.EndHorizontal();
        }

        private void DrawCancelButton()
        {
            if (GUILayout.Button(CancelButtonText, GUILayout.Width(ButtonWidth), GUILayout.Height(ButtonHeight)))
            {
                Close();
            }
        }

        private void DrawConfirmButton()
        {
            if (GUILayout.Button(ConfirmButtonText, GUILayout.Width(ButtonWidth), GUILayout.Height(ButtonHeight)))
            {
                onConfirm?.Invoke();
                Close();
            }
        }

        private void HandleKeyboard()
        {
            if (Event.current.type == EventType.KeyDown)
            {
                switch (Event.current.keyCode)
                {
                    case KeyCode.Return:
                    case KeyCode.KeypadEnter:
                        onConfirm?.Invoke();
                        Close();
                        Event.current.Use();
                        break;

                    case KeyCode.Escape:
                        Close();
                        Event.current.Use();
                        break;
                }
            }
        }
    }
}
