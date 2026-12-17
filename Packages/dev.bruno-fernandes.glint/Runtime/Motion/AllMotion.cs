using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace BrunoCPF.Glint
{
    /// <summary>Finishes when every tracked motion has finished. Used by Stagger.</summary>
    internal sealed class AllMotion : Motion
    {
        private readonly List<MotionHandle> _children = new List<MotionHandle>();
        private readonly Action _childDone;
        private int _pending;

        internal AllMotion()
        {
            _childDone = ChildDone;
            Reduced = Reduced.Keep;
        }

        internal override bool IsTimed => false;

        internal override string Kind => "All";

        internal void Track(MotionHandle handle)
        {
            Motion? motion = handle.Live;
            if (motion == null)
            {
                return;
            }

            _children.Add(handle);
            _pending++;
            motion.AddContinuation(_childDone);
        }

        protected override void OnBegin()
        {
            if (_pending == 0)
            {
                Finish(true);
            }
        }

        protected override void Apply(float progress)
        {
        }

        protected override void OnEnd(bool completed)
        {
            if (completed)
            {
                return;
            }

            for (int i = 0; i < _children.Count; i++)
            {
                _children[i].Cancel();
            }
        }

        protected override void CompleteChildren()
        {
            for (int i = 0; i < _children.Count; i++)
            {
                _children[i].Complete();
            }
        }

        protected override void DescribeDetails(StringBuilder builder) =>
            builder.Append(" waiting on ").Append(_pending.ToString(CultureInfo.InvariantCulture)).Append('/')
                .Append(_children.Count.ToString(CultureInfo.InvariantCulture));

        private void ChildDone()
        {
            _pending--;
            if (_pending == 0 && State != MotionState.Done)
            {
                Finish(true);
            }
        }
    }
}
