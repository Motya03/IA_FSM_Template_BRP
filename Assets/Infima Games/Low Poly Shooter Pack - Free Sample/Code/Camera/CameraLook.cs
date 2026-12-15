
using UnityEngine;

namespace InfimaGames.LowPolyShooterPack
{
    public class CameraLook : MonoBehaviour
    {
        #region FIELDS SERIALIZED

        [Header("Settings")]

        [SerializeField]
        private Vector2 sensitivity = new Vector2(1, 1);

        [SerializeField]
        private Vector2 yClamp = new Vector2(-60, 60);

        [SerializeField]
        private bool smooth;

        [SerializeField]
        private float interpolationSpeed = 25.0f;

        [Header("Arduino Gyroscope")]

        [SerializeField]
        private ArduinoInputReader arduino;

        [SerializeField]
        private bool useGyroscope = true;

        [Header("Gyroscope Settings")]

        [SerializeField]
        private Vector2 gyroSensitivity = new Vector2(8f, 3f);

        [SerializeField]
        private float gyroDeadZone = 2f;

        [SerializeField]
        private float gyroSmoothing = 12f;

        [SerializeField]
        private float calibrationTime = 1f;

        #endregion

        #region FIELDS

        private CharacterBehaviour playerCharacter;
        private Rigidbody playerCharacterRigidbody;

        private Quaternion rotationCharacter;
        private Quaternion rotationCamera;

        // Calibration
        private float gyroCenterX;
        private float gyroCenterY;

        private float calibrationTimer;
        private float calibrationSumX;
        private float calibrationSumY;
        private int calibrationSamples;

        private bool calibrated;

        // Gyroscope smoothing
        private float smoothGyroX;
        private float smoothGyroY;

        #endregion

        #region UNITY

        private void Awake()
        {
            playerCharacter = ServiceLocator.Current
                .Get<IGameModeService>()
                .GetPlayerCharacter();

            playerCharacterRigidbody =
                playerCharacter.GetComponent<Rigidbody>();
        }

        private void Start()
        {
            rotationCharacter =
                playerCharacter.transform.localRotation;

            rotationCamera = transform.localRotation;
        }

        private void LateUpdate()
        {
            Vector2 frameInput = Vector2.zero;

            // MOUSE INPUT
            if (playerCharacter.IsCursorLocked())
            {
                frameInput = playerCharacter.GetInputLook();
                frameInput *= sensitivity;
            }

            // GYROSCOPE INPUT
            Vector2 gyroInput = GetGyroscopeInput();

            frameInput += gyroInput;

            // YAW
            Quaternion rotationYaw =
                Quaternion.Euler(0f, frameInput.x, 0f);

            // PITCH
            Quaternion rotationPitch =
                Quaternion.Euler(-frameInput.y, 0f, 0f);

            rotationCamera *= rotationPitch;
            rotationCharacter *= rotationYaw;

            Quaternion localRotation = transform.localRotation;

            if (smooth)
            {
                localRotation = Quaternion.Slerp(
                    localRotation,
                    rotationCamera,
                    Time.deltaTime * interpolationSpeed
                );

                playerCharacterRigidbody.MoveRotation(
                    Quaternion.Slerp(
                        playerCharacterRigidbody.rotation,
                        rotationCharacter,
                        Time.deltaTime * interpolationSpeed
                    )
                );
            }
            else
            {
                localRotation *= rotationPitch;
                localRotation = Clamp(localRotation);

                playerCharacterRigidbody.MoveRotation(
                    playerCharacterRigidbody.rotation * rotationYaw
                );

                rotationCamera = localRotation;
            }

            transform.localRotation = localRotation;
        }

        #endregion

        #region GYROSCOPE

        private Vector2 GetGyroscopeInput()
        {
            if (!useGyroscope || arduino == null)
                return Vector2.zero;

            if (!arduino.dataReceived)
                return Vector2.zero;

            // CALIBRATION
            if (!calibrated)
            {
                calibrationSumX += arduino.gyroX;
                calibrationSumY += arduino.gyroY;

                calibrationSamples++;
                calibrationTimer += Time.deltaTime;

                if (calibrationTimer >= calibrationTime)
                {
                    gyroCenterX =
                        calibrationSumX / calibrationSamples;

                    gyroCenterY =
                        calibrationSumY / calibrationSamples;

                    calibrated = true;

                    Debug.Log("Gyroscope calibrated");

                    Debug.Log(
                        "Center X: " + gyroCenterX +
                        " | Center Y: " + gyroCenterY
                    );
                }

                return Vector2.zero;
            }

            // REMOVE RESTING OFFSET
            float x = arduino.gyroX - gyroCenterX;
            float y = arduino.gyroY - gyroCenterY;

            // DEADZONE
            x = ApplyDeadZone(x);
            y = ApplyDeadZone(y);

            // SMOOTHING
            float t = 1f - Mathf.Exp(
                -gyroSmoothing * Time.deltaTime
            );

            smoothGyroX = Mathf.Lerp(smoothGyroX, x, t);
            smoothGyroY = Mathf.Lerp(smoothGyroY, y, t);

            // CONVERT TO CAMERA ROTATION
            float yaw =
                smoothGyroX * gyroSensitivity.x * Time.deltaTime;

            float pitch =
                smoothGyroY * gyroSensitivity.y * Time.deltaTime;

            return new Vector2(yaw, pitch);
        }

        private float ApplyDeadZone(float value)
        {
            if (Mathf.Abs(value) <= gyroDeadZone)
                return 0f;

            return Mathf.Sign(value) *
                   (Mathf.Abs(value) - gyroDeadZone);
        }

        #endregion

        #region FUNCTIONS

        private Quaternion Clamp(Quaternion rotation)
        {
            rotation.x /= rotation.w;
            rotation.y /= rotation.w;
            rotation.z /= rotation.w;
            rotation.w = 1.0f;

            float pitch = 2.0f * Mathf.Rad2Deg *
                          Mathf.Atan(rotation.x);

            pitch = Mathf.Clamp(
                pitch,
                yClamp.x,
                yClamp.y
            );

            rotation.x = Mathf.Tan(
                0.5f * Mathf.Deg2Rad * pitch
            );

            return rotation;
        }

        #endregion
    }
}
