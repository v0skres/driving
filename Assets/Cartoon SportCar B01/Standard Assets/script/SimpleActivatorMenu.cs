using UnityEngine;
using UnityEngine.UI; // Добавляем это пространство имен

namespace UnityStandardAssets.Utility
{
    public class SimpleActivatorMenu : MonoBehaviour
    {
        // Заменяем GUIText на Text
        public Text camSwitchButton; // ? ИЗМЕНИЛИ ТИП
        public GameObject[] objects;

        private int m_CurrentActiveObject;

        private void OnEnable()
        {
            // active object starts from first in array
            m_CurrentActiveObject = 0;
            if (camSwitchButton != null)
                camSwitchButton.text = objects[m_CurrentActiveObject].name;
        }

        public void NextCamera()
        {
            int nextactiveobject = m_CurrentActiveObject + 1 >= objects.Length ? 0 : m_CurrentActiveObject + 1;

            for (int i = 0; i < objects.Length; i++)
            {
                if (objects[i] != null)
                    objects[i].SetActive(i == nextactiveobject);
            }

            m_CurrentActiveObject = nextactiveobject;
            if (camSwitchButton != null)
                camSwitchButton.text = objects[m_CurrentActiveObject].name;
        }
    }
}