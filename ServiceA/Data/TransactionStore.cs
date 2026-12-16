using ServiceA.Models;

namespace ServiceA.Data;

public class TransactionStore
{
    private readonly List<Transaction> _transactions = new();

    public List<Transaction> GetAll()
    {
        return _transactions;
    }

    public Transaction? GetById(string id)
    {
        return _transactions.FirstOrDefault(t => t.Id == id);
    }

    public void Add(Transaction transaction)
    {
        _transactions.Add(transaction);
    }

    public bool HasActiveEnrolment(string teamId, string courseId)
    {
        return _transactions.Any(t =>
            t.TeamId == teamId &&
            t.CourseId == courseId &&
            t.Status == "Active");
    }

    public bool Update(Transaction transaction)
    {
        var existing = GetById(transaction.Id);

        if (existing == null)
            return false;

        existing.TeamId = transaction.TeamId;
        existing.CourseId = transaction.CourseId;
        existing.ResourceId = transaction.ResourceId;
        existing.Seats = transaction.Seats;
        existing.Status = transaction.Status;

        return true;
    }

    public bool Delete(string id)
    {
        var transaction = GetById(id);

        if (transaction == null)
            return false;

        _transactions.Remove(transaction);
        return true;
    }
}