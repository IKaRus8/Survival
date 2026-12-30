using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace Utilities
{
    [CustomPropertyDrawer(typeof(RequiredReferenceAttribute))]
    internal sealed class RequiredReferenceDrawer : PropertyDrawer
    {
        private const string MissingReferenceMessage = "Назначьте обязательную ссылку.";

        public override VisualElement CreatePropertyGUI(SerializedProperty property)
        {
            var field = new PropertyField(property, preferredLabel);
            if (property.propertyType != SerializedPropertyType.ObjectReference)
            {
                return field;
            }

            var container = new VisualElement();
            var helpBox = new HelpBox(MissingReferenceMessage, HelpBoxMessageType.Error);
            helpBox.style.display = HasMissingReference(property) ? DisplayStyle.Flex : DisplayStyle.None;

            container.Add(field);
            container.Add(helpBox);

            string propertyPath = property.propertyPath;
            container.TrackSerializedObjectValue(property.serializedObject, serializedObject =>
            {
                using var current = serializedObject.FindProperty(propertyPath);
                helpBox.style.display = HasMissingReference(current) ? DisplayStyle.Flex : DisplayStyle.None;
            });

            return container;
        }

        public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
        {
            float fieldHeight = EditorGUI.GetPropertyHeight(property, label, true);
            return HasMissingReference(property)
                ? fieldHeight + EditorGUIUtility.standardVerticalSpacing + HelpBoxHeight
                : fieldHeight;
        }

        public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
        {
            bool showHelpBox = HasMissingReference(property);
            float fieldHeight = EditorGUI.GetPropertyHeight(property, label, true);
            var fieldRect = new Rect(position.x, position.y, position.width, fieldHeight);
            EditorGUI.PropertyField(fieldRect, property, label, true);

            if (showHelpBox)
            {
                var helpBoxRect = new Rect(position.x, fieldRect.yMax + EditorGUIUtility.standardVerticalSpacing,
                    position.width, HelpBoxHeight);
                EditorGUI.HelpBox(EditorGUI.IndentedRect(helpBoxRect), MissingReferenceMessage, MessageType.Error);
            }
        }

        private static float HelpBoxHeight => 2f * EditorGUIUtility.singleLineHeight;

        private static bool HasMissingReference(SerializedProperty property)
        {
            if (property?.propertyType != SerializedPropertyType.ObjectReference)
            {
                return false;
            }

            if (property.objectReferenceValue == null)
            {
                return true;
            }

            if (!property.hasMultipleDifferentValues)
            {
                return false;
            }

            foreach (var target in property.serializedObject.targetObjects)
            {
                using var serializedTarget = new SerializedObject(target);
                using var targetProperty = serializedTarget.FindProperty(property.propertyPath);
                if (targetProperty?.propertyType == SerializedPropertyType.ObjectReference
                    && targetProperty.objectReferenceValue == null)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
