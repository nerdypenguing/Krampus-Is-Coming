using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class CameraManager : MonoBehaviour
{
    [SerializeField] private Unity.Cinemachine.CinemachineVirtualCamera _mainCamera;
    [SerializeField] private Unity.Cinemachine.CinemachineVirtualCamera _noDeadZoneCam;
    [SerializeField] private float _mainCamDeadzoneHeight = 0.4f;
    [SerializeField] private float _lerpTime = 0.25f;
    [SerializeField] private float _timeForSwitch = 0.5f;
    private PlayerMovement _playerYT;
    private PlayerSM _playerStateMachineKNew;

    private bool _isMainCamera;
    private bool _isNoDeadZoneCamera;

    private float _timer;

    private float _maxFallSpeed;

    public enum PlayerType
    {
        YT,
        StateMachine,
    }
    [SerializeField] private PlayerType _playerType;

    private void OnValidate()
    {
        switch (_playerType)
        {
            case PlayerType.YT:

                _mainCamera.Follow = GameObject.FindGameObjectWithTag("Player").transform;
                break;

            case PlayerType.StateMachine:

                _noDeadZoneCam.Follow = GameObject.FindGameObjectWithTag("Player").transform;
                break;
        }

    }

    private void Awake()
    {
        switch (_playerType)
        {
            case PlayerType.YT:

                _playerYT = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerMovement>();
                _maxFallSpeed = _playerYT.MoveStats.MaxFallSpeed;
                break;

            case PlayerType.StateMachine:

                _playerStateMachineKNew = GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerSM>();
                _maxFallSpeed = _playerStateMachineKNew.MoveStats.MaxFallSpeed;
                break;
        }

        SwitchToMainCamera(false);
    }

    private void FixedUpdate()
    {
        float verticalVelocity = 0f;
        bool isWallSliding = false;

        switch (_playerType)
        {
            case PlayerType.YT:

                verticalVelocity = _playerYT.Velocity.y;
                isWallSliding = _playerYT.IsWallSliding;
                break;

            case PlayerType.StateMachine:

                verticalVelocity = _playerStateMachineKNew.Velocity.y;
                isWallSliding = _playerStateMachineKNew.IsWallSliding;
                break;
        }


        if (verticalVelocity <= -_maxFallSpeed)
        {
            if (_isMainCamera)
            {
                _timer += Time.fixedDeltaTime;
                if (_timer > _timeForSwitch)
                {
                    SwitchToNoDeadZoneCamera();
                    _timer = 0f;
                }
            }
        }

        else if (isWallSliding)
        {
            if (!_isNoDeadZoneCamera)
            {
                _timer += Time.fixedDeltaTime;
                if (_timer > _timeForSwitch)
                {
                    SwitchToNoDeadZoneCamera();
                    _timer = 0f;
                }

            }
        }

        else if (_isNoDeadZoneCamera)
        {
            SwitchToMainCamera(true);
            //_timer = 0f;
        }

    }

    public void SwitchToMainCamera(bool runTimer)
    {
        if (runTimer)
        {
            StartCoroutine(ReturnToNormalDeadZone());
        }
        else
        {
            _mainCamera.enabled = true;
            _noDeadZoneCam.enabled = false;

            _isNoDeadZoneCamera = false;
            _isMainCamera = true;
        }        
    }

    private IEnumerator ReturnToNormalDeadZone()
    {
        _mainCamera.enabled = true;
        _noDeadZoneCam.enabled = false;

        _isNoDeadZoneCamera = false;
        _isMainCamera = true;

        Unity.Cinemachine.CinemachineFramingTransposer transposer = _mainCamera.GetCinemachineComponent<Unity.Cinemachine.CinemachineFramingTransposer>();

        transposer.m_DeadZoneHeight = 0f;
        yield return new WaitForSeconds(0.1f);

        float elapsedTime = 0f;
        while(elapsedTime < _lerpTime)
        {
            elapsedTime += Time.deltaTime;

            float lerpedAmount = Mathf.Lerp(0f, _mainCamDeadzoneHeight, (elapsedTime / _lerpTime));
            transposer.m_DeadZoneHeight = lerpedAmount;

            yield return null;
        }
    }

    public void SwitchToNoDeadZoneCamera()
    {
        _noDeadZoneCam.enabled = true;
        _mainCamera.enabled = false;

        _isNoDeadZoneCamera = true;
        _isMainCamera = false;
    }
}
