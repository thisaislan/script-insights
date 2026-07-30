using System;
using UnityEditor;
using UnityEngine;

namespace Thisaislan.ScriptInsights.Editor.Dialogs
{
    public class RenameDialogWindow : EditorWindow
    {
        private static readonly Vector2 WindowSize = new Vector2(340, 150);

        private const string WindowTitle = "Rename Script";
        private const string ConfirmButtonText = "Rename";
        private const string CancelButtonText = "Cancel";
        private const string InputFieldLabel = "New Name";
        private const string OriginalLabel = "Original";
        private const string RenameFieldControlName = "RenameField";

        private const float SideMargin = 14f;
        private const float TopMargin = 12f;
        private const float LabelSpacing = 2f;
        private const float FieldSpacing = 8f;
        private const float SeparatorSpacing = 10f;
        private const float ButtonWidth = 90f;
        private const float ButtonHeight = 28f;
        private const float SeparatorHeight = 1f;
        private const float BottomPadding = 20f;
        private const float ButtonGap = 6f;

        private static readonly Color SeparatorColor = new Color(0.5f, 0.5f, 0.5f, 0.3f);

        private string newName = "";
        private string originalName = "";
        private Action<string> onConfirm;
        private bool focusSet;

        public static void ShowDialog(string currentName, Action<string> confirmCallback)
        {
            RenameDialogWindow window = CreateInstance<RenameDialogWindow>();
            window.originalName = currentName;
            window.newName = currentName;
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

            EditorGUILayout.BeginHorizontal();
            GUILayout.Space(SideMargin);
            EditorGUILayout.BeginVertical();

            DrawOriginalName();
            DrawInputField();

            EditorGUILayout.EndVertical();
            GUILayout.Space(SideMargin);
            EditorGUILayout.EndHorizontal();

            GUILayout.FlexibleSpace();

            DrawSeparator();

            DrawButtons();
            GUILayout.Space(BottomPadding);
            GUILayout.EndVertical();

            AutoFocusInputField();
        }

        private void DrawOriginalName()
        {
            using (new EditorGUI.DisabledGroupScope(true))
            {
                EditorGUILayout.LabelField(OriginalLabel, originalName, EditorStyles.miniLabel);
            }
        }

        private void DrawInputField()
        {
            GUILayout.Space(LabelSpacing);
            EditorGUILayout.LabelField(InputFieldLabel, EditorStyles.boldLabel);
            GUI.SetNextControlName(RenameFieldControlName);
            GUILayout.Space(FieldSpacing);
            newName = EditorGUILayout.TextField(newName);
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
            GUI.enabled = !string.IsNullOrEmpty(newName) && newName != originalName;

            if (GUILayout.Button(ConfirmButtonText, GUILayout.Width(ButtonWidth), GUILayout.Height(ButtonHeight)))
            {
                OnRenameConfirmed();
            }

            GUI.enabled = true;
        }

        private void HandleKeyboard()
        {
            if (Event.current.type == EventType.KeyDown)
            {
                switch (Event.current.keyCode)
                {
                    case KeyCode.Return:
                    case KeyCode.KeypadEnter:

                        if (!string.IsNullOrEmpty(newName) && newName != originalName)
                        {
                            OnRenameConfirmed();
                        }

                        Event.current.Use();
                        break;

                    case KeyCode.Escape:
                        Close();
                        Event.current.Use();
                        break;
                }
            }
        }

        private void AutoFocusInputField()
        {
            if (!focusSet && Event.current.type == EventType.Repaint)
            {
                focusSet = true;
                EditorGUI.FocusTextInControl(RenameFieldControlName);
            }
        }

        private void OnRenameConfirmed()
        {
            onConfirm?.Invoke(newName);
            Close();
        }
    }
}
