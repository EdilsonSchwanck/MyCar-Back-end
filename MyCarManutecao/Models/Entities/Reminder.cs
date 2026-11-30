using MyCarManutecao.Models.Enums;

namespace MyCarManutecao.Models.Entities;

/// <summary>
/// Lembrete de manutenção. Vence por data, por quilometragem ou pelo que vier primeiro.
/// Quando tem intervalo (ex.: a cada 10.000 km ou 12 meses) ele é recorrente:
/// ao ser concluído, o próximo ciclo é agendado automaticamente.
/// </summary>
public class Reminder : VehicleOwnedEntity
{
    public ReminderType Type { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime? DueDate { get; set; }
    public int? DueOdometer { get; set; }
    public bool IsDone { get; set; }
    public string? Notes { get; set; }

    // ----- Recorrência ("a cada X km ou Y meses, o que vier primeiro")
    public int? IntervalKm { get; set; }
    public int? IntervalMonths { get; set; }
    public DateTime? LastDoneDate { get; set; }
    public int? LastDoneOdometer { get; set; }

    // ----- Controle de notificação (evita avisar o mesmo estado repetidas vezes)
    public ReminderStatus? LastNotifiedStatus { get; set; }
    public DateTime? LastNotifiedAt { get; set; }

    public bool IsRecurring => IntervalKm is > 0 || IntervalMonths is > 0;

    /// <summary>Calcula o vencimento a partir da última execução + intervalos.</summary>
    public void ScheduleFrom(DateTime baseDate, int baseOdometer)
    {
        LastDoneDate = baseDate;
        LastDoneOdometer = baseOdometer;
        DueDate = IntervalMonths is > 0 ? baseDate.AddMonths(IntervalMonths.Value) : null;
        DueOdometer = IntervalKm is > 0 ? baseOdometer + IntervalKm.Value : null;
        IsDone = false;
        ResetNotification();
    }

    /// <summary>
    /// Conclui o lembrete. Se for recorrente, agenda o próximo ciclo a partir
    /// da data/km em que a manutenção foi feita; senão, apenas marca como concluído.
    /// </summary>
    public void Complete(DateTime doneDate, int doneOdometer)
    {
        if (IsRecurring)
        {
            ScheduleFrom(doneDate, doneOdometer);
        }
        else
        {
            IsDone = true;
            ResetNotification();
        }
    }

    public void Reopen()
    {
        IsDone = false;
        ResetNotification();
    }

    public void ResetNotification()
    {
        LastNotifiedStatus = null;
        LastNotifiedAt = null;
    }
}
