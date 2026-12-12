namespace MilkTeaShop.App.Models;

/// <summary>
/// Trạng thái tủ tiền thối (Cash Register) với các mệnh giá 1k, 2k, 5k, 10k, 20k.
/// </summary>
public sealed class CashRegisterState
{
    public static IReadOnlyList<int> Denominations { get; } = [1_000, 2_000, 5_000, 10_000, 20_000];

    public bool IsOpen { get; set; }
    public int CustomerSlotIndex { get; set; } = -1;
    public int TableNumber { get; set; }
    public int BillTotal { get; set; }
    public int PaidAmount { get; set; }
    public int ChangeDue => Math.Max(0, PaidAmount - BillTotal);
    public int SelectedChangeAmount { get; set; }
    public string? FeedbackMessage { get; set; }
    public Dictionary<int, int> SelectedBillCounts { get; } = new();

    public void Open(int customerSlotIndex, int tableNumber, int billTotal, int paidAmount)
    {
        IsOpen = true;
        CustomerSlotIndex = customerSlotIndex;
        TableNumber = tableNumber;
        BillTotal = billTotal;
        PaidAmount = paidAmount;
        SelectedChangeAmount = 0;
        FeedbackMessage = null;
        SelectedBillCounts.Clear();
    }

    public void AddBill(int denomination)
    {
        SelectedChangeAmount += denomination;
        SelectedBillCounts[denomination] = SelectedBillCounts.TryGetValue(denomination, out var count)
            ? count + 1
            : 1;
        FeedbackMessage = null;
    }

    public void ClearSelection()
    {
        SelectedChangeAmount = 0;
        SelectedBillCounts.Clear();
        FeedbackMessage = null;
    }

    public void Reset()
    {
        IsOpen = false;
        CustomerSlotIndex = -1;
        TableNumber = 0;
        BillTotal = 0;
        PaidAmount = 0;
        ClearSelection();
    }
}
