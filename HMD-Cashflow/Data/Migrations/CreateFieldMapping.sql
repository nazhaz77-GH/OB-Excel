-- Creates ob schema and OB_FieldMapping table, seeds all 114 column mappings.
-- Default ExcelColumnName matches SqlColumnName.
-- Run once against hmd-finance-db.

IF NOT EXISTS (SELECT 1 FROM sys.schemas WHERE name = 'ob')
    EXEC('CREATE SCHEMA ob');

IF OBJECT_ID('ob.OB_FieldMapping', 'U') IS NULL
CREATE TABLE [ob].[OB_FieldMapping] (
    [Id]              INT IDENTITY(1,1) PRIMARY KEY,
    [SqlColumnName]   NVARCHAR(100) NOT NULL,
    [ExcelColumnName] NVARCHAR(100) NOT NULL,
    [OccurrenceIndex] INT           NOT NULL DEFAULT 1,
    [IsRequired]      BIT           NOT NULL DEFAULT 0
);

-- Seed only if empty
IF NOT EXISTS (SELECT 1 FROM ob.OB_FieldMapping)
BEGIN
    INSERT INTO ob.OB_FieldMapping (SqlColumnName, ExcelColumnName, OccurrenceIndex, IsRequired) VALUES
    -- Primary Key
    ('Seeker',                                  'Seeker',                                  1, 1),
    -- Sales Order
    ('Sales Order Type',                        'Sales Order Type',                        1, 0),
    ('Sales Order',                             'Sales Order',                             1, 0),
    ('Sales Order Item',                        'Sales Order Item',                        1, 0),
    ('External Reference',                      'External Reference',                      1, 0),
    ('Sales Org',                               'Sales Org',                               1, 0),
    ('Sales Organization',                      'Sales Organization',                      1, 0),
    -- Sold-To / Ship-To
    ('Sold-To Party',                           'Sold-To Party',                           1, 0),
    ('Sold-To Name',                            'Sold-To Name',                            1, 0),
    ('Country Code of Sold-To',                 'Country Code of Sold-To',                 1, 0),
    ('Country of Sold-To',                      'Country of Sold-To',                      1, 0),
    ('Ship-To Party',                           'Ship-To Party',                           1, 0),
    ('Ship-To name',                            'Ship-To name',                            1, 0),
    ('Country Code of Ship-to',                 'Country Code of Ship-to',                 1, 0),
    ('Country of Ship-to',                      'Country of Ship-to',                      1, 0),
    -- Material
    ('Material Code',                           'Material Code',                           1, 1),
    ('Material Description',                    'Material Description',                    1, 0),
    ('PH',                                      'PH',                                      1, 0),
    -- Quantities
    ('Requested Quantity',                      'Requested Quantity',                      1, 0),
    ('Confirmed Quantity',                      'Confirmed Quantity',                      1, 0),
    ('Delivered Quantity',                      'Delivered Quantity',                      1, 0),
    ('Invoiced Quantity',                       'Invoiced Quantity',                       1, 0),
    -- Dates
    ('Requested Date (Header)',                 'Requested Date (Header)',                 1, 0),
    ('Requested Delivery Date (Item)',          'Requested Delivery Date (Item)',          1, 0),
    ('PGI Date',                                'PGI Date',                                1, 0),
    ('Sales Order Created On',                  'Sales Order Created On',                  1, 0),
    ('Customer Reference Date',                 'Customer Reference Date',                 1, 0),
    -- Blocks / Status
    ('Delivery Block (Header)',                 'Delivery Block (Header)',                 1, 0),
    ('Overall Block',                           'Overall Block',                           1, 0),
    ('Allocation Block',                        'Allocation Block',                        1, 0),
    ('Overall Credit Check',                    'Overall Credit Check',                    1, 0),
    ('Item Credit Check',                       'Item Credit Check',                       1, 0),
    ('Billing Block',                           'Billing Block',                           1, 0),
    ('Status (Header)',                         'Status (Header)',                         1, 0),
    ('Cancellation Status (Header)',            'Cancellation Status (Header)',            1, 0),
    ('Rejection Reason',                        'Rejection Reason',                        1, 0),
    -- Delivery / Invoice
    ('Ext. Delivery ID',                        'Ext. Delivery ID',                        1, 1),
    ('Outbound Delivery',                       'Outbound Delivery',                       1, 1),
    ('Shipment Date',                           'Shipment Date',                           1, 0),
    ('Invoice',                                 'Invoice',                                 1, 0),
    ('Inv created on date',                     'Inv created on date',                     1, 0),
    ('Billing Date',                            'Billing Date',                            1, 0),
    ('Net Value',                               'Net Value',                               1, 0),
    ('Gross Value',                             'Gross Value',                             1, 0),
    ('Tax Amount',                              'Tax Amount',                              1, 0),
    ('Transactional Currency for Net Value',    'Transactional Currency for Net Value',    1, 0),
    ('Unit Price',                              'Unit Price',                              1, 0),
    -- Plant / Order Admin
    ('Plant ID',                                'Plant ID',                                1, 0),
    ('SO Item Category',                        'SO Item Category',                        1, 0),
    ('Plant Name',                              'Plant Name',                              1, 0),
    ('Sales order created by',                  'Sales order created by',                  1, 0),
    ('Incoterms',                               'Incoterms',                               1, 0),
    ('Incoterms Location',                      'Incoterms Location',                      1, 0),
    ('Payment Terms',                           'Payment Terms',                           1, 0),
    ('Payment Term Description',                'Payment Term Description',                1, 0),
    -- LSP / Vendor
    ('LSP ID',                                  'LSP ID',                                  1, 0),
    ('LSP Name',                                'LSP Name',                                1, 0),
    ('Vendor',                                  'Vendor',                                  1, 0),
    ('Tariff Code',                             'Tariff Code',                             1, 0),
    ('Country of Origin',                       'Country of Origin',                       1, 0),
    -- Proforma / CCE
    ('Proforma Invoice ID',                     'Proforma Invoice ID',                     1, 0),
    ('Proforma Invoice Date',                   'Proforma Invoice Date',                   1, 0),
    ('CCE Status',                              'CCE Status',                              1, 0),
    ('Orig. RDD (ZZ_VDATU)',                    'Orig. RDD (ZZ_VDATU)',                    1, 0),
    -- Product
    ('Color',                                   'Color',                                   1, 0),
    ('Product Division',                        'Product Division',                        1, 0),
    ('Final Destination Country',               'Final Destination Country',               1, 0),
    ('Pricing Unit (PC)',                       'Pricing Unit (PC)',                       1, 0),
    ('Product Unit',                            'Product Unit',                            1, 0),
    ('Shipping Condition',                      'Shipping Condition',                      1, 0),
    ('Shipping Mode',                           'Shipping Mode',                           1, 0),
    ('MDS Item Category',                       'MDS Item Category',                       1, 0),
    ('MDS status',                              'MDS status',                              1, 0),
    ('Customer Material',                       'Customer Material',                       1, 0),
    -- Planning
    ('Month',                                   'Month',                                   1, 0),
    ('CYWEEK',                                  'CYWEEK',                                  1, 0),
    ('Internal Name',                           'Internal Name',                           1, 0),
    -- Block Flags
    ('Prepayment Block2',                       'Prepayment Block2',                       1, 0),
    ('Overall Block2',                          'Overall Block2',                          1, 0),
    ('Item Level Delivery Block2',              'Item Level Delivery Block2',              1, 0),
    -- Geography / Logistics
    ('Sold to Country',                         'Sold to Country',                         1, 0),
    ('LSU',                                     'LSU',                                     1, 0),
    ('Ship to Country',                         'Ship to Country',                         1, 0),
    ('Delivery Center',                         'Delivery Center',                         1, 0),
    -- Derived Flags
    ('Confirmed-Delivered',                     'Confirmed-Delivered',                     1, 0),
    ('> 7 Days',                                '> 7 Days',                                1, 0),
    ('Delivery Block (Header) 2',               'Delivery Block (Header) 2',               1, 0),
    ('Block status',                            'Block status',                            1, 0),
    ('Invoice status',                          'Invoice status',                          1, 0),
    ('Delivery Status',                         'Delivery Status',                         1, 0),
    -- PO Fields
    ('PO Seeker',                               'PO Seeker',                               1, 0),
    ('Purchase Order ID',                       'Purchase Order ID',                       1, 0),
    ('Purchase Order Item',                     'Purchase Order Item',                     1, 0),
    ('Ordered Quantity',                        'Ordered Quantity',                        1, 0),
    ('ODM Delivered Quantity',                  'Delivered Quantity',                      2, 0),
    ('ODM Invoiced Quantity',                   'Invoiced Quantity',                       2, 0),
    ('Supplier',                                'Supplier',                                1, 0),
    ('Supplier Name',                           'Supplier Name',                           1, 0),
    ('PO Availability',                         'PO Availability',                         1, 0),
    ('SW readiness status',                     'SW readiness status',                     1, 0),
    ('PO Creation Date',                        'PO Creation Date',                        1, 0),
    ('Fulfillment Method',                      'Fulfillment Method',                      1, 0),
    ('Charger',                                 'Charger',                                 1, 0),
    ('Factory',                                 'Factory',                                 1, 0),
    ('Priority',                                'Priority',                                1, 0),
    ('Delivery Week',                           'Delivery Week',                           1, 0),
    ('LO',                                      'LO',                                      1, 0),
    ('SP/FP Mainboards',                        'SP/FP Mainboards',                        1, 0),
    ('Final Product Division',                  'Final Product Division',                  1, 0),
    ('Factory(CSP)',                            'Factory(CSP)',                            1, 0),
    ('Vendor allocation Check',                 'Vendor allocation Check',                 1, 0),
    -- Audit / Dedup
    ('Duplicate order lines seeker',            'Duplicate order lines seeker',            1, 0),
    ('Status',                                  'Status',                                  1, 0),
    ('Missing Invoice check',                   'Missing Invoice check',                   1, 0);
END
