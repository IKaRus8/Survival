using System;
using Logic.Interfaces.Unity;
using R3;
using UnityEngine;

namespace Logic.Services.Input
{
    public class MobileInput : IInput, IDisposable
    {
        private readonly UI.Input.FloatingJoystick _joystick;
        private readonly IDisposable _updateDisposable;
        
        public Vector3 Direction { get; private set; }

        public MobileInput(UI.Input.FloatingJoystick joystick)
        {
            _joystick = joystick; 
        
            _updateDisposable = Observable.EveryUpdate().Subscribe(TickUpdate);
        }

        private void TickUpdate(Unit _)
        {
            var direction = _joystick.Direction;
            Direction = new Vector3(direction.x, 0f, direction.y);
        }

        public void Dispose()
        {
            _updateDisposable?.Dispose();
        }
    }
}