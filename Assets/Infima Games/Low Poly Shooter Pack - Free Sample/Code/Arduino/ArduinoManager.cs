
using UnityEngine;
using System.IO.Ports;
using System;

public class ArduinoInputReader : MonoBehaviour
{
    public static ArduinoInputReader Instance;

    [Header("Serial Settings")]
    public string portName = "COM3";
    public int baudRate = 9600;

    private SerialPort serial;

    [Header("Joystick")]
    public int joystickX;
    public int joystickY;

    public float horizontal;
    public float vertical;

    [Header("Joystick Settings")]
    public float smoothSpeed = 5f;
    public float joystickDeadZone = 0.1f;

    private float targetHorizontal;
    private float targetVertical;

    [Header("Buttons")]
    public bool menu;
    public bool shoot;
    public bool reload;

    [Header("Gyroscope")]
    public int gyroX;
    public int gyroY;
    public int gyroZ;

    [Header("Connection")]
    public bool dataReceived;
    public bool isConnected;

    private void Awake()
    {
        Instance = this;
    }

    private void Start()
    {
        serial = new SerialPort(portName, baudRate);
        serial.ReadTimeout = 20;

        try
        {
            serial.Open();
            serial.ReadTimeout = 20;

            isConnected = true;

            Debug.Log("Arduino connected: " + portName);
        }
        catch (Exception e)
        {
            isConnected = false;
            Debug.LogError("Arduino connection error: " + e.Message);
        }
    }

    private void Update()
    {
        if (serial == null || !serial.IsOpen)
            return;

        try
        {
            string data = serial.ReadLine();
            string[] values = data.Split(',');

            if (values.Length != 8)
                return;

            // JOYSTICK
            joystickX = int.Parse(values[0]);
            joystickY = int.Parse(values[1]);

            targetHorizontal = Mathf.Clamp(
                (joystickX - 512f) / 512f,
                -1f,
                1f
            );

            targetVertical = Mathf.Clamp(
                (joystickY - 512f) / 512f,
                -1f,
                1f
            );

            if (Mathf.Abs(targetHorizontal) < joystickDeadZone)
                targetHorizontal = 0f;

            if (Mathf.Abs(targetVertical) < joystickDeadZone)
                targetVertical = 0f;

            // BUTTONS
            menu = values[2] == "1";
            shoot = values[3] == "1";
            reload = values[4] == "1";

            // GYROSCOPE RAW VALUES
            gyroX = 1023 - int.Parse(values[5]);
            gyroY = 1023 - int.Parse(values[6]);
            gyroZ = 1023 - int.Parse(values[7]);

            dataReceived = true;
        }
        catch (TimeoutException)
        {
        }
        catch (FormatException)
        {
            Debug.LogWarning("Invalid Arduino data format");
        }
        catch (Exception e)
        {
            Debug.LogWarning("Arduino read error: " + e.Message);
        }

        // JOYSTICK SMOOTHING
        horizontal = Mathf.Lerp(
            horizontal,
            targetHorizontal,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );

        vertical = Mathf.Lerp(
            vertical,
            targetVertical,
            1f - Mathf.Exp(-smoothSpeed * Time.deltaTime)
        );
    }

    // =============================
    // AMMO LED
    // =============================

    public void SetAmmoLed(bool enabled)
    {
        if (serial == null || !serial.IsOpen)
            return;

        try
        {
            serial.WriteLine(enabled ? "LED_ON" : "LED_OFF");
        }
        catch (Exception e)
        {
            Debug.LogWarning("LED command error: " + e.Message);
        }
    }

    private void OnApplicationQuit()
    {
        CloseConnection();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        CloseConnection();
    }

    private void CloseConnection()
    {
        if (serial != null && serial.IsOpen)
        {
            serial.Close();
            Debug.Log("Arduino disconnected");
        }
    }
}
