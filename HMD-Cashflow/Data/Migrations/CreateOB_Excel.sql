-- Creates ob schema and OB_Excel table with 114 columns.
-- Run once against hmd-finance-db.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'ob')
    EXEC('CREATE SCHEMA ob');

CREATE TABLE [ob].[OB_Excel] (
    -- Primary Key
    [Seeker]                              NVARCHAR(50)    NOT NULL,

    -- Sales Order
    [Sales Order Type]                    NVARCHAR(10)    NULL,
    [Sales Order]                         NVARCHAR(20)    NULL,
    [Sales Order Item]                    NVARCHAR(10)    NULL,
    [External Reference]                  NVARCHAR(100)   NULL,
    [Sales Org]                           NVARCHAR(10)    NULL,
    [Sales Organization]                  NVARCHAR(100)   NULL,

    -- Sold-To / Ship-To
    [Sold-To Party]                       NVARCHAR(20)    NULL,
    [Sold-To Name]                        NVARCHAR(200)   NULL,
    [Country Code of Sold-To]             NVARCHAR(5)     NULL,
    [Country of Sold-To]                  NVARCHAR(100)   NULL,
    [Ship-To Party]                       NVARCHAR(20)    NULL,
    [Ship-To name]                        NVARCHAR(200)   NULL,
    [Country Code of Ship-to]             NVARCHAR(5)     NULL,
    [Country of Ship-to]                  NVARCHAR(100)   NULL,

    -- Material
    [Material Code]                       NVARCHAR(50)    NULL,
    [Material Description]                NVARCHAR(200)   NULL,
    [PH]                                  NVARCHAR(20)    NULL,

    -- Quantities
    [Requested Quantity]                  INT             NULL,
    [Confirmed Quantity]                  INT             NULL,
    [Delivered Quantity]                  INT             NULL,
    [Invoiced Quantity]                   INT             NULL,

    -- Dates
    [Requested Date (Header)]             DATE            NULL,
    [Requested Delivery Date (Item)]      DATE            NULL,
    [PGI Date]                            DATE            NULL,
    [Sales Order Created On]              DATE            NULL,
    [Customer Reference Date]             DATE            NULL,

    -- Blocks / Status
    [Delivery Block (Header)]             NVARCHAR(50)    NULL,
    [Overall Block]                       NVARCHAR(50)    NULL,
    [Allocation Block]                    NVARCHAR(50)    NULL,
    [Overall Credit Check]                NVARCHAR(200)   NULL,
    [Item Credit Check]                   NVARCHAR(50)    NULL,
    [Billing Block]                       NVARCHAR(50)    NULL,
    [Status (Header)]                     NVARCHAR(100)   NULL,
    [Cancellation Status (Header)]        NVARCHAR(100)   NULL,
    [Rejection Reason]                    NVARCHAR(50)    NULL,

    -- Delivery / Invoice
    [Ext. Delivery ID]                    NVARCHAR(50)    NULL,
    [Outbound Delivery]                   NVARCHAR(20)    NULL,
    [Shipment Date]                       DATE            NULL,
    [Invoice]                             NVARCHAR(20)    NULL,
    [Inv created on date]                 DATE            NULL,
    [Billing Date]                        DATE            NULL,
    [Net Value]                           DECIMAL(18,2)   NULL,
    [Gross Value]                         DECIMAL(18,2)   NULL,
    [Tax Amount]                          DECIMAL(18,2)   NULL,
    [Transactional Currency for Net Value] NVARCHAR(5)    NULL,
    [Unit Price]                          DECIMAL(18,4)   NULL,

    -- Plant / Order Admin
    [Plant ID]                            NVARCHAR(10)    NULL,
    [SO Item Category]                    NVARCHAR(10)    NULL,
    [Plant Name]                          NVARCHAR(100)   NULL,
    [Sales order created by]              NVARCHAR(20)    NULL,
    [Incoterms]                           NVARCHAR(10)    NULL,
    [Incoterms Location]                  NVARCHAR(200)   NULL,
    [Payment Terms]                       NVARCHAR(10)    NULL,
    [Payment Term Description]            NVARCHAR(200)   NULL,

    -- LSP / Vendor
    [LSP ID]                              NVARCHAR(20)    NULL,
    [LSP Name]                            NVARCHAR(200)   NULL,
    [Vendor]                              NVARCHAR(20)    NULL,
    [Tariff Code]                         NVARCHAR(20)    NULL,
    [Country of Origin]                   NVARCHAR(5)     NULL,

    -- Proforma / CCE
    [Proforma Invoice ID]                 NVARCHAR(20)    NULL,
    [Proforma Invoice Date]               DATE            NULL,
    [CCE Status]                          NVARCHAR(50)    NULL,
    [Orig. RDD (ZZ_VDATU)]               NVARCHAR(50)    NULL,

    -- Product
    [Color]                               NVARCHAR(50)    NULL,
    [Product Division]                    NVARCHAR(100)   NULL,
    [Final Destination Country]           NVARCHAR(5)     NULL,
    [Pricing Unit (PC)]                   DECIMAL(18,2)   NULL,
    [Product Unit]                        NVARCHAR(100)   NULL,
    [Shipping Condition]                  NVARCHAR(10)    NULL,
    [Shipping Mode]                       NVARCHAR(50)    NULL,
    [MDS Item Category]                   NVARCHAR(50)    NULL,
    [MDS status]                          NVARCHAR(50)    NULL,
    [Customer Material]                   NVARCHAR(50)    NULL,

    -- Planning
    [Month]                               INT             NULL,
    [CYWEEK]                              NVARCHAR(20)    NULL,
    [Internal Name]                       NVARCHAR(100)   NULL,

    -- Block Flags
    [Prepayment Block2]                   NVARCHAR(10)    NULL,
    [Overall Block2]                      NVARCHAR(10)    NULL,
    [Item Level Delivery Block2]          NVARCHAR(10)    NULL,

    -- Geography / Logistics
    [Sold to Country]                     NVARCHAR(100)   NULL,
    [LSU]                                 NVARCHAR(20)    NULL,
    [Ship to Country]                     NVARCHAR(100)   NULL,
    [Delivery Center]                     NVARCHAR(100)   NULL,

    -- Derived Flags
    [Confirmed-Delivered]                 INT             NULL,
    [> 7 Days]                            BIT             NULL,
    [Delivery Block (Header) 2]           NVARCHAR(50)    NULL,
    [Block status]                        BIT             NULL,
    [Invoice status]                      NVARCHAR(50)    NULL,
    [Delivery Status]                     NVARCHAR(50)    NULL,

    -- PO Fields
    [PO Seeker]                           NVARCHAR(50)    NULL,
    [Purchase Order ID]                   NVARCHAR(20)    NULL,
    [Purchase Order Item]                 NVARCHAR(10)    NULL,
    [Ordered Quantity]                    INT             NULL,
    [ODM Delivered Quantity]              INT             NULL,
    [ODM Invoiced Quantity]               INT             NULL,
    [Supplier]                            NVARCHAR(20)    NULL,
    [Supplier Name]                       NVARCHAR(200)   NULL,
    [PO Availability]                     NVARCHAR(20)    NULL,
    [SW readiness status]                 NVARCHAR(100)   NULL,
    [PO Creation Date]                    DATE            NULL,
    [Fulfillment Method]                  NVARCHAR(50)    NULL,
    [Charger]                             NVARCHAR(50)    NULL,
    [Factory]                             NVARCHAR(50)    NULL,
    [Priority]                            NVARCHAR(50)    NULL,
    [Delivery Week]                       NVARCHAR(20)    NULL,
    [LO]                                  NVARCHAR(20)    NULL,
    [SP/FP Mainboards]                    NVARCHAR(50)    NULL,
    [Final Product Division]              NVARCHAR(100)   NULL,
    [Factory(CSP)]                        NVARCHAR(50)    NULL,
    [Vendor allocation Check]             BIT             NULL,

    -- Audit / Dedup
    [Duplicate order lines seeker]        NVARCHAR(100)   NULL,
    [Status]                              NVARCHAR(50)    NULL,
    [Missing Invoice check]               NVARCHAR(50)    NULL,

    CONSTRAINT [PK_OB_Excel] PRIMARY KEY CLUSTERED ([Seeker])
);
