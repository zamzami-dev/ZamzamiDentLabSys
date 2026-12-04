using Domain.Enums;
using System;
using System.Collections.Generic;

namespace Application.DTOs
{
    public class MaterialDto
    {
        public int MaterialID { get; set; }
        public int? SupplierID { get; set; }
        public int? UnitID { get; set; }
        public string? UnitName { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string MaterialType { get; set; } = string.Empty;
        public string Unit { get; set; } = string.Empty;
        public decimal QtyOnHand { get; set; }
        public decimal MinStockLevel { get; set; }
        public decimal ReorderQty { get; set; }
        public decimal UnitCost { get; set; }
        public decimal StockValue { get; set; }
        public string StockStatus { get; set; } = string.Empty;
        public string? SupplierName { get; set; }
        public bool IsActive { get; set; }
    }

    public class CreateMaterialCommand
    {
        public int? SupplierID { get; set; }
        public int? UnitID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public MaterialType MaterialType { get; set; } = MaterialType.Other;
        public string Unit { get; set; } = string.Empty;
        public decimal MinStockLevel { get; set; } = 0;
        public decimal ReorderQty { get; set; } = 0;
        public decimal UnitCost { get; set; } = 0;
    }

    public class InventoryMovementDto
    {
        public int MovementID { get; set; }
        public int MaterialID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string MovementType { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; }
        public decimal TotalCost { get; set; }
        public DateTime MovementDate { get; set; }
        public int? CaseID { get; set; }
        public int? PurchaseID { get; set; }
        public string? Reference { get; set; }
        public string? Notes { get; set; }
        public string SourceType { get; set; } = "Manual";
    }

    public class CreateInventoryMovementCommand
    {
        public int MaterialID { get; set; }
        public MovementType MovementType { get; set; } = MovementType.IN;
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; } = 0;
        public int? CaseID { get; set; }
        public int? PurchaseID { get; set; }
        public string? Reference { get; set; }
        public string? Notes { get; set; }
    }

    public class StockAlertDto
    {
        public int AlertID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public string AlertType { get; set; } = string.Empty;
        public decimal CurrentQty { get; set; }
        public decimal MinLevel { get; set; }
        public bool IsResolved { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class PurchaseDto
    {
        public int PurchaseID { get; set; }
        public string SupplierName { get; set; } = string.Empty;
        public DateTime PurchaseDate { get; set; }
        public string? InvoiceNumber { get; set; }
        public decimal TotalAmount { get; set; }
        public decimal AmountPaid { get; set; }
        public string PaymentStatus { get; set; } = string.Empty;
        public List<PurchaseItemDto> Items { get; set; } = new();
    }

    public class PurchaseItemDto
    {
        public int PurchaseItemID { get; set; }
        public string MaterialName { get; set; } = string.Empty;
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; }
        public decimal LineTotal { get; set; }
    }

    public class CreatePurchaseCommand
    {
        public int SupplierID { get; set; }
        public string? InvoiceNumber { get; set; }
        public decimal TaxAmount { get; set; } = 0;
        public string? Notes { get; set; }
        public List<CreatePurchaseItemCommand> Items { get; set; } = new();
    }

    public class CreatePurchaseItemCommand
    {
        public int MaterialID { get; set; }
        public decimal Qty { get; set; }
        public decimal UnitCost { get; set; }
    }
}
