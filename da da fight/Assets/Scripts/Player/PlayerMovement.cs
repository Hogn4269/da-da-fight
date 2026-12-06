using UnityEngine;
using PurrNet;
using Unity.Cinemachine; // You need this for CinemachineVirtualCamera

[RequireComponent(typeof(Rigidbody))]
public class PlayerMovement : NetworkIdentity
{
    [SerializeField] private float _speed;
    [SerializeField] private CinemachineCamera _playerCamera;

    private Rigidbody _rigidbody;

    private void Awake()
    {
        TryGetComponent(out _rigidbody);
    }

    protected override void OnSpawned()
    {
        base.OnSpawned();

        enabled = isOwner;

        _playerCamera.Priority.Value = isOwner ? 10 : 0;
        if(isOwner)
            _playerCamera.transform.SetParent(null);
    
    }
    private void FixedUpdate()
    {
        var input = new Vector3(Input.GetAxisRaw("Horizontal"), 0 , Input.GetAxisRaw("Vertical"));
        if(input.magnitude  > 1)
            input.Normalize();


        var  movement = input * _speed;
        _rigidbody.linearVelocity = movement;

        if(_rigidbody.linearVelocity != Vector3.zero )
            transform.rotation = Quaternion.LookRotation(_rigidbody.linearVelocity, Vector3.up);
    }

}