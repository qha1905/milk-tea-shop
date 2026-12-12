using MilkTeaShop.App.Models;

namespace MilkTeaShop.App.Systems;

/// <summary>
/// Hệ thống điều phối nhịp đếm ngược thời gian trong Serving Phase.
/// </summary>
public sealed class ServingPhaseSystem
{
    public void Update(GameSessionState session, double deltaTime)
    {
        if (session.TimeRemaining <= 0)
        {
            session.TimeRemaining = 0;
            return;
        }

        session.TimeRemaining = Math.Max(0, session.TimeRemaining - deltaTime);
    }
}
