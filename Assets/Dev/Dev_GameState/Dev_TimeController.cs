using System;
using System.Collections.Generic;

namespace FloodGame.Dev.GameState
{
    public sealed class Dev_PreparationSchedule
    {
        public Dev_PreparationSchedule(DateTime? startDate, DateTime? endDate, int totalTurns)
        {
            StartDate = startDate?.Date;
            EndDate = endDate?.Date;
            TotalTurns = totalTurns;
        }

        public DateTime? StartDate { get; }
        public DateTime? EndDate { get; }
        public int TotalTurns { get; }

        public bool TryValidate(out string error)
        {
            if (!StartDate.HasValue || !EndDate.HasValue || EndDate < StartDate || TotalTurns < 1)
            {
                error = "Preparation requires valid start and end dates in order and a positive turn count.";
                return false;
            }

            error = null;
            return true;
        }
    }

    public readonly struct Dev_PreparationTime
    {
        internal Dev_PreparationTime(DateTime date, int totalTurns, int completedTurns)
        {
            Date = date;
            TotalTurns = totalTurns;
            CompletedTurns = completedTurns;
        }

        public DateTime Date { get; }
        public int TotalTurns { get; }
        public int CompletedTurns { get; }
        public int CurrentTurn => CompletedTurns == TotalTurns ? TotalTurns : CompletedTurns + 1;
    }

    internal sealed class Dev_TimeController
    {
        private readonly Dev_PreparationSchedule _schedule;
        private readonly List<ScheduledWork> _pending = new List<ScheduledWork>();
        private readonly HashSet<string> _usedIds = new HashSet<string>(StringComparer.Ordinal);
        private int _completedTurns;

        internal Dev_TimeController(Dev_PreparationSchedule schedule)
        {
            _schedule = schedule;
        }

        internal Dev_PreparationTime GetPreparationTime()
        {
            DateTime start = _schedule.StartDate.Value;
            long span = (_schedule.EndDate.Value - start).Days;
            long elapsedDays = span * _completedTurns / _schedule.TotalTurns;
            return new Dev_PreparationTime(start.AddDays(elapsedDays), _schedule.TotalTurns, _completedTurns);
        }

        internal GameStateResult TrySchedulePreparationWork(string id, int dueCompletedTurn,
            Func<GameStateResult> complete)
        {
            if (string.IsNullOrWhiteSpace(id) || complete == null ||
                dueCompletedTurn <= _completedTurns || dueCompletedTurn > _schedule.TotalTurns)
            {
                return GameStateResult.Failure(GameStateFailureCode.InvalidArgument,
                    "Scheduling requires an ID, a completion handler, and a remaining Preparation turn.");
            }

            if (!_usedIds.Add(id))
                return GameStateResult.Failure(GameStateFailureCode.RedundantRequest,
                    $"Preparation work '{id}' already used this ID in the current scenario.");

            var item = new ScheduledWork(id, dueCompletedTurn, complete);
            int index = _pending.FindIndex(pending => pending.DueCompletedTurn > dueCompletedTurn);
            _pending.Insert(index < 0 ? _pending.Count : index, item);
            return GameStateResult.Success(true);
        }

        internal GameStateResult TryCancelPreparationWork(string id)
        {
            int index = _pending.FindIndex(item => item.Id == id);
            if (index < 0)
                return GameStateResult.Failure(GameStateFailureCode.InvalidArgument,
                    $"Preparation work '{id}' is not pending.");

            _pending.RemoveAt(index);
            return GameStateResult.Success(true);
        }

        internal GameStateResult TryCommitDueWork(int prospectiveCompletedTurns)
        {
            bool committedWork = false;
            while (_pending.Count > 0 && _pending[0].DueCompletedTurn <= prospectiveCompletedTurns)
            {
                ScheduledWork item = _pending[0];
                GameStateResult result = item.Complete();
                if (result == null || !result.Succeeded)
                {
                    return GameStateResult.Failure(GameStateFailureCode.PreparationWorkFailed,
                        $"Preparation work '{item.Id}' failed: {result?.Message ?? "No result returned."}",
                        committedWork);
                }

                _pending.RemoveAt(0);
                committedWork = true;
            }

            return GameStateResult.Success(committedWork);
        }

        internal Dev_PreparationTime CompletePreparationTurn(int prospectiveCompletedTurns)
        {
            _completedTurns = prospectiveCompletedTurns;
            return GetPreparationTime();
        }

        private sealed class ScheduledWork
        {
            internal ScheduledWork(string id, int dueCompletedTurn, Func<GameStateResult> complete)
            {
                Id = id;
                DueCompletedTurn = dueCompletedTurn;
                Complete = complete;
            }

            internal string Id { get; }
            internal int DueCompletedTurn { get; }
            internal Func<GameStateResult> Complete { get; }
        }
    }
}
