using Domain.Enums;
using Domain.Events;
using Domain.Exceptions;
using Domain.ValueObjects;

namespace Domain.SeedWork
{
    /// <summary>
    /// Operatörün sahadan girdiği, sahibinin onaylayıp gerektiğinde düzelttiği kayıtların ortak tabanı
    /// (puantaj, yakıt, masraf).
    /// </summary>
    public abstract class ApprovableRecord : FullAuditedEntity, ITenantEntity
    {
        public Guid CompanyId { get; protected set; }
        public RecordStatus Status { get; protected set; } = RecordStatus.Pending;
        /// <summary>Sahibi/yönetici tarafından en az bir kez düzeltildi mi?</summary>
        public bool IsCorrected { get; protected set; }
        public Guid? ApprovedBy { get; protected set; }
        public DateTime? ApprovedAt { get; protected set; }

        /// <summary>Bu kaydı kapatan hesap ödemesi. Doluysa kayıt operatöre ödenmiştir ve değiştirilemez.</summary>
        public Guid? SettlementId { get; private set; }

        protected abstract RecordType RecordType { get; }
        protected abstract Guid? OwnerDriverId { get; }

        /// <summary>Kaydın ait olduğu operatör (yoksa null).</summary>
        public Guid? GetOwnerDriverId() => OwnerDriverId;

        public void Approve(Guid approvedBy)
        {
            if (Status == RecordStatus.Approved) return;
            Status = RecordStatus.Approved;
            ApprovedBy = approvedBy;
            ApprovedAt = DateTime.UtcNow;
            AddDomainEvent(new RecordApprovedDomainEvent(RecordType, Id, CompanyId, OwnerDriverId));
        }

        public void MarkSettled(Guid settlementId)
        {
            EnsureNotSettled();
            SettlementId = settlementId;
        }

        public void ClearSettlement() => SettlementId = null;

        /// <summary>Kısmen de olsa ödemesi yapılmış kayıt silinemez.</summary>
        public virtual void EnsureCanDelete() => EnsureNotSettled();

        public void EnsureNotSettled()
        {
            if (SettlementId.HasValue)
                throw new BusinessRuleException("Bu kaydın ödemesi yapılmış, değiştirilemez. Önce Hesap kapatma sayfasından ilgili ödemeyi geri alın.");
        }

        public void Unapprove()
        {
            EnsureNotSettled();
            Status = RecordStatus.Pending;
            ApprovedBy = null;
            ApprovedAt = null;
        }

        /// <summary>Operatör yalnızca kendi, henüz onaylanmamış kaydını değiştirebilir.</summary>
        protected void EnsureDriverCanEdit(Guid driverId)
        {
            if (OwnerDriverId != driverId) throw new ForbiddenDomainException("Bu kayıt size ait değil.");
            EnsureNotSettled();
            if (Status == RecordStatus.Approved) throw new BusinessRuleException("Onaylanmış kayıt değiştirilemez. Düzeltme için yöneticinize başvurun.");
        }

        protected void RaiseSubmitted(bool isUpdate) =>
            AddDomainEvent(new RecordSubmittedDomainEvent(RecordType, Id, CompanyId, OwnerDriverId, isUpdate));

        /// <summary>Düzeltmeyi kaydeder; değişiklik yoksa false döner.</summary>
        protected bool RaiseCorrected(List<FieldChange> changes, string reason)
        {
            if (changes.Count == 0) return false;
            if (string.IsNullOrWhiteSpace(reason)) throw new BusinessRuleException("Düzeltme gerekçesi yazılmalıdır.");
            IsCorrected = true;
            AddDomainEvent(new RecordCorrectedDomainEvent(RecordType, Id, CompanyId, OwnerDriverId, changes, reason.Trim()));
            return true;
        }
    }
}
