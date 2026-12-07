using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System.Text;
using System.Collections.Generic;

public class SensorManager : MonoBehaviour
{
    public TMP_Text sensorText;

    private List<Sensor> sensores = new List<Sensor>();

    void Start()
    {
        foreach (InputDevice device in InputSystem.devices)
        {
            if (device is Sensor sensor)
            {
                InputSystem.EnableDevice(sensor);
                sensores.Add(sensor);

                Debug.Log("Sensor activado: " + sensor.name);
            }
        }
    }

    void Update()
    {
        StringBuilder texto = new StringBuilder();

        texto.AppendLine("Sensores detectados: " + sensores.Count);
        texto.AppendLine();

        foreach (Sensor sensor in sensores)
        {
            texto.AppendLine(sensor.displayName + ":");

            foreach (var control in sensor.children)
            {
                texto.AppendLine(
                    "  " + control.name + ": " +
                    control.ReadValueAsObject()
                );
            }

            texto.AppendLine();
        }

        if (sensores.Count == 0)
        {
            texto.AppendLine("No hay sensores disponibles.");
        }

        sensorText.text = texto.ToString();
    }

    void OnDestroy()
    {
        foreach (Sensor sensor in sensores)
        {
            InputSystem.DisableDevice(sensor);
        }
    }
}