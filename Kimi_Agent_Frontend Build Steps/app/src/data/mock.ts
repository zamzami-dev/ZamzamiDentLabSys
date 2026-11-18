import type { Case, Clinic, Dentist, Patient, Product, Material, Invoice, Payment, Technician, WorkStage, DashboardStats, MonthlyData, StatusBreakdown } from '@/types';

export const dashboardStats: DashboardStats = {
  totalCases: 1248,
  activeCases: 86,
  completedCases: 1056,
  overdueCases: 12,
  totalClinics: 48,
  totalDentists: 72,
  totalPatients: 1856,
  revenue: 485600,
  pendingInvoices: 23,
  lowStock: 8,
};

export const monthlyData: MonthlyData[] = [
  { month: 'Jan', cases: 89, revenue: 32000 },
  { month: 'Feb', cases: 95, revenue: 36500 },
  { month: 'Mar', cases: 110, revenue: 42000 },
  { month: 'Apr', cases: 105, revenue: 39800 },
  { month: 'May', cases: 120, revenue: 45000 },
  { month: 'Jun', cases: 98, revenue: 38000 },
  { month: 'Jul', cases: 115, revenue: 44000 },
  { month: 'Aug', cases: 108, revenue: 41000 },
  { month: 'Sep', cases: 125, revenue: 48000 },
  { month: 'Oct', cases: 130, revenue: 51000 },
  { month: 'Nov', cases: 118, revenue: 46000 },
  { month: 'Dec', cases: 135, revenue: 55000 },
];

export const statusBreakdown: StatusBreakdown[] = [
  { status: 'Received', count: 156, color: '#3b82f6' },
  { status: 'In Progress', count: 86, color: '#f59e0b' },
  { status: 'On Hold', count: 24, color: '#ef4444' },
  { status: 'Quality Check', count: 18, color: '#8b5cf6' },
  { status: 'Completed', count: 892, color: '#10b981' },
  { status: 'Delivered', count: 164, color: '#06b6d4' },
];

export const cases: Case[] = [
  {
    id: 1, caseNumber: 'C-2026-001', patientName: 'Ahmed Hassan', dentistName: 'Dr. Mohamed Ali', clinicName: 'Smile Care Center', product: 'Zirconia Crown', material: 'Zirconia', status: 'inProgress', priority: 'high', dueDate: '2026-06-02', receivedDate: '2026-05-28', teeth: '16', shade: 'A2', notes: 'Anterior tooth, high aesthetic requirement',
    steps: [
      { id: 1, name: 'Model Preparation', status: 'completed', technician: 'Khaled', startedAt: '2026-05-28', completedAt: '2026-05-28' },
      { id: 2, name: 'Wax-up', status: 'completed', technician: 'Khaled', startedAt: '2026-05-28', completedAt: '2026-05-29' },
      { id: 3, name: 'Milling', status: 'in_progress', technician: 'Omar', startedAt: '2026-05-30' },
      { id: 4, name: 'Staining & Glazing', status: 'pending', technician: '' },
      { id: 5, name: 'Quality Check', status: 'pending', technician: '' },
    ],
  },
  {
    id: 2, caseNumber: 'C-2026-002', patientName: 'Sarah Johnson', dentistName: 'Dr. Emily White', clinicName: 'Dental Excellence', product: 'PFM Bridge', material: 'Porcelain-Fused Metal', status: 'received', priority: 'normal', dueDate: '2026-06-05', receivedDate: '2026-05-30', teeth: '14-16', shade: 'A3', notes: 'Posterior bridge',
    steps: [
      { id: 1, name: 'Model Preparation', status: 'in_progress', technician: 'Khaled', startedAt: '2026-05-30' },
      { id: 2, name: 'Metal Framework', status: 'pending', technician: '' },
      { id: 3, name: 'Porcelain Build-up', status: 'pending', technician: '' },
      { id: 4, name: 'Quality Check', status: 'pending', technician: '' },
    ],
  },
  {
    id: 3, caseNumber: 'C-2026-003', patientName: 'Fatima Al-Rashid', dentistName: 'Dr. Khalid Omar', clinicName: 'Al-Noor Dental', product: 'E-max Veneer', material: 'IPS E-max', status: 'qc', priority: 'urgent', dueDate: '2026-05-31', receivedDate: '2026-05-27', teeth: '11, 21', shade: 'BL2', notes: 'Minimal prep veneers, patient is model',
    steps: [
      { id: 1, name: 'Model Preparation', status: 'completed', technician: 'Sami', startedAt: '2026-05-27', completedAt: '2026-05-27' },
      { id: 2, name: 'Wax-up', status: 'completed', technician: 'Sami', startedAt: '2026-05-27', completedAt: '2026-05-28' },
      { id: 3, name: 'Pressing', status: 'completed', technician: 'Omar', startedAt: '2026-05-28', completedAt: '2026-05-29' },
      { id: 4, name: 'Staining & Glazing', status: 'completed', technician: 'Sami', startedAt: '2026-05-29', completedAt: '2026-05-30' },
      { id: 5, name: 'Quality Check', status: 'in_progress', technician: 'Hassan', startedAt: '2026-05-30' },
    ],
  },
  {
    id: 4, caseNumber: 'C-2026-004', patientName: 'John Smith', dentistName: 'Dr. Robert Brown', clinicName: 'City Dental Clinic', product: 'Full Denture', material: 'Acrylic', status: 'completed', priority: 'normal', dueDate: '2026-06-01', receivedDate: '2026-05-25', teeth: 'Full Upper', shade: 'A2', notes: 'Immediate denture, extraction healed',
    steps: [
      { id: 1, name: 'Impression', status: 'completed', technician: 'Amira', startedAt: '2026-05-25', completedAt: '2026-05-25' },
      { id: 2, name: 'Wax Try-in', status: 'completed', technician: 'Amira', startedAt: '2026-05-26', completedAt: '2026-05-27' },
      { id: 3, name: 'Processing', status: 'completed', technician: 'Amira', startedAt: '2026-05-27', completedAt: '2026-05-29' },
      { id: 4, name: 'Quality Check', status: 'completed', technician: 'Hassan', startedAt: '2026-05-29', completedAt: '2026-05-30' },
    ],
  },
  {
    id: 5, caseNumber: 'C-2026-005', patientName: 'Layla Mahmoud', dentistName: 'Dr. Nour El-Din', clinicName: 'Royal Dental Care', product: 'Implant Crown', material: 'Titanium + Zirconia', status: 'onHold', priority: 'high', dueDate: '2026-06-03', receivedDate: '2026-05-29', teeth: '36', shade: 'A3', notes: 'Waiting for scan body from clinic',
    steps: [
      { id: 1, name: 'Model Preparation', status: 'completed', technician: 'Khaled', startedAt: '2026-05-29', completedAt: '2026-05-29' },
      { id: 2, name: 'Scan Body Integration', status: 'pending', technician: '' },
      { id: 3, name: 'Design & Milling', status: 'pending', technician: '' },
      { id: 4, name: 'Quality Check', status: 'pending', technician: '' },
    ],
  },
  {
    id: 6, caseNumber: 'C-2026-006', patientName: 'Omar Khaled', dentistName: 'Dr. Samir Fayed', clinicName: 'Elite Dental Lab Partners', product: 'Night Guard', material: 'Soft EVA', status: 'inProgress', priority: 'normal', dueDate: '2026-06-04', receivedDate: '2026-05-30', teeth: 'Full Arch', shade: 'Clear', notes: 'Soft material, bruxism case',
    steps: [
      { id: 1, name: 'Model Preparation', status: 'completed', technician: 'Amira', startedAt: '2026-05-30', completedAt: '2026-05-30' },
      { id: 2, name: 'Thermoforming', status: 'in_progress', technician: 'Amira', startedAt: '2026-05-31' },
      { id: 3, name: 'Finishing', status: 'pending', technician: '' },
      { id: 4, name: 'Quality Check', status: 'pending', technician: '' },
    ],
  },
  {
    id: 7, caseNumber: 'C-2026-007', patientName: 'Nadia Salem', dentistName: 'Dr. Hana Ibrahim', clinicName: 'Pearl Dental', product: 'Orthodontic Retainer', material: 'Wire + Acrylic', status: 'received', priority: 'low', dueDate: '2026-06-08', receivedDate: '2026-05-31', teeth: 'Upper & Lower', shade: 'Pink', notes: 'Hawley retainer, standard design',
    steps: [
      { id: 1, name: 'Model Preparation', status: 'pending', technician: '' },
      { id: 2, name: 'Wire Bending', status: 'pending', technician: '' },
      { id: 3, name: 'Acrylic Work', status: 'pending', technician: '' },
      { id: 4, name: 'Quality Check', status: 'pending', technician: '' },
    ],
  },
  {
    id: 8, caseNumber: 'C-2026-008', patientName: 'Karim Fouad', dentistName: 'Dr. Ahmed Salah', clinicName: 'Smile Care Center', product: 'Zirconia Crown', material: 'Zirconia', status: 'delivered', priority: 'normal', dueDate: '2026-05-28', receivedDate: '2026-05-24', teeth: '26', shade: 'A2', notes: '',
    steps: [
      { id: 1, name: 'Model Preparation', status: 'completed', technician: 'Khaled', startedAt: '2026-05-24', completedAt: '2026-05-24' },
      { id: 2, name: 'Design', status: 'completed', technician: 'Omar', startedAt: '2026-05-24', completedAt: '2026-05-25' },
      { id: 3, name: 'Milling', status: 'completed', technician: 'Omar', startedAt: '2026-05-25', completedAt: '2026-05-26' },
      { id: 4, name: 'Staining & Glazing', status: 'completed', technician: 'Sami', startedAt: '2026-05-26', completedAt: '2026-05-27' },
      { id: 5, name: 'Quality Check', status: 'completed', technician: 'Hassan', startedAt: '2026-05-27', completedAt: '2026-05-28' },
    ],
  },
];

export const clinics: Clinic[] = [
  { id: 1, name: 'Smile Care Center', contactPerson: 'Dr. Mohamed Ali', phone: '+20 123 456 7890', email: 'info@smilecare.com', address: '123 El-Gomhoreya St', city: 'Cairo', status: 'active', casesCount: 156 },
  { id: 2, name: 'Dental Excellence', contactPerson: 'Dr. Emily White', phone: '+20 111 222 3333', email: 'contact@dentalexcellence.com', address: '45 Ramses St', city: 'Cairo', status: 'active', casesCount: 134 },
  { id: 3, name: 'Al-Noor Dental', contactPerson: 'Dr. Khalid Omar', phone: '+20 100 555 7777', email: 'alnoor@dental.com', address: '78 Tahrir Square', city: 'Cairo', status: 'active', casesCount: 98 },
  { id: 4, name: 'City Dental Clinic', contactPerson: 'Dr. Robert Brown', phone: '+20 122 333 4444', email: 'citydental@clinic.com', address: '12 Alex Road', city: 'Alexandria', status: 'active', casesCount: 87 },
  { id: 5, name: 'Royal Dental Care', contactPerson: 'Dr. Nour El-Din', phone: '+20 101 999 8888', email: 'royal@dentalcare.com', address: '5 Nile Corniche', city: 'Cairo', status: 'active', casesCount: 76 },
  { id: 6, name: 'Elite Dental Lab Partners', contactPerson: 'Dr. Samir Fayed', phone: '+20 112 777 6666', email: 'elite@dentallab.com', address: '33 El-Maadi St', city: 'Cairo', status: 'active', casesCount: 65 },
  { id: 7, name: 'Pearl Dental', contactPerson: 'Dr. Hana Ibrahim', phone: '+20 103 444 5555', email: 'pearl@dental.com', address: '19 Port Said St', city: 'Alexandria', status: 'inactive', casesCount: 43 },
  { id: 8, name: 'Family Dental Care', contactPerson: 'Dr. Layla Hassan', phone: '+20 115 666 7777', email: 'family@dental.com', address: '8 Shobra St', city: 'Cairo', status: 'active', casesCount: 112 },
];

export const dentists: Dentist[] = [
  { id: 1, name: 'Dr. Mohamed Ali', specialty: 'Prosthodontics', phone: '+20 123 456 7890', email: 'mohamed.ali@smilecare.com', clinicId: 1, clinicName: 'Smile Care Center', casesCount: 89 },
  { id: 2, name: 'Dr. Emily White', specialty: 'General Dentistry', phone: '+20 111 222 3333', email: 'emily@dentalexcellence.com', clinicId: 2, clinicName: 'Dental Excellence', casesCount: 76 },
  { id: 3, name: 'Dr. Khalid Omar', specialty: 'Orthodontics', phone: '+20 100 555 7777', email: 'khalid@alnoor.com', clinicId: 3, clinicName: 'Al-Noor Dental', casesCount: 65 },
  { id: 4, name: 'Dr. Robert Brown', specialty: 'Endodontics', phone: '+20 122 333 4444', email: 'robert@citydental.com', clinicId: 4, clinicName: 'City Dental Clinic', casesCount: 54 },
  { id: 5, name: 'Dr. Nour El-Din', specialty: 'Implantology', phone: '+20 101 999 8888', email: 'nour@royaldental.com', clinicId: 5, clinicName: 'Royal Dental Care', casesCount: 48 },
  { id: 6, name: 'Dr. Samir Fayed', specialty: 'Prosthodontics', phone: '+20 112 777 6666', email: 'samir@elite.com', clinicId: 6, clinicName: 'Elite Dental Lab Partners', casesCount: 72 },
  { id: 7, name: 'Dr. Hana Ibrahim', specialty: 'Pediatric Dentistry', phone: '+20 103 444 5555', email: 'hana@pearldental.com', clinicId: 7, clinicName: 'Pearl Dental', casesCount: 43 },
  { id: 8, name: 'Dr. Ahmed Salah', specialty: 'General Dentistry', phone: '+20 106 222 3333', email: 'ahmed.salah@smilecare.com', clinicId: 1, clinicName: 'Smile Care Center', casesCount: 67 },
];

export const patients: Patient[] = [
  { id: 1, name: 'Ahmed Hassan', phone: '+20 100 111 2222', email: 'ahmed.hassan@email.com', gender: 'male', age: 34, address: 'Nasr City, Cairo', dentistId: 1, dentistName: 'Dr. Mohamed Ali', casesCount: 3 },
  { id: 2, name: 'Sarah Johnson', phone: '+20 101 333 4444', email: 'sarah.j@email.com', gender: 'female', age: 28, address: 'Maadi, Cairo', dentistId: 2, dentistName: 'Dr. Emily White', casesCount: 2 },
  { id: 3, name: 'Fatima Al-Rashid', phone: '+20 102 555 6666', email: 'fatima.ar@email.com', gender: 'female', age: 42, address: 'Zamalek, Cairo', dentistId: 3, dentistName: 'Dr. Khalid Omar', casesCount: 5 },
  { id: 4, name: 'John Smith', phone: '+20 103 777 8888', email: 'john.smith@email.com', gender: 'male', age: 56, address: 'Gleem, Alexandria', dentistId: 4, dentistName: 'Dr. Robert Brown', casesCount: 1 },
  { id: 5, name: 'Layla Mahmoud', phone: '+20 104 999 0000', email: 'layla.m@email.com', gender: 'female', age: 31, address: 'Heliopolis, Cairo', dentistId: 5, dentistName: 'Dr. Nour El-Din', casesCount: 2 },
  { id: 6, name: 'Omar Khaled', phone: '+20 105 123 4567', email: 'omar.k@email.com', gender: 'male', age: 39, address: 'Mohandeseen, Cairo', dentistId: 6, dentistName: 'Dr. Samir Fayed', casesCount: 4 },
  { id: 7, name: 'Nadia Salem', phone: '+20 106 987 6543', email: 'nadia.s@email.com', gender: 'female', age: 25, address: 'San Stefano, Alexandria', dentistId: 7, dentistName: 'Dr. Hana Ibrahim', casesCount: 1 },
  { id: 8, name: 'Karim Fouad', phone: '+20 107 456 7890', email: 'karim.f@email.com', gender: 'male', age: 45, address: 'New Cairo', dentistId: 8, dentistName: 'Dr. Ahmed Salah', casesCount: 6 },
];

export const products: Product[] = [
  { id: 1, name: 'Zirconia Crown', category: 'crown', description: 'Full contour zirconia crown, high strength', basePrice: 2800, status: 'active' },
  { id: 2, name: 'PFM Bridge', category: 'crown', description: 'Porcelain-fused-to-metal bridge', basePrice: 2200, status: 'active' },
  { id: 3, name: 'E-max Veneer', category: 'veneer', description: 'IPS E-max pressed veneer', basePrice: 3500, status: 'active' },
  { id: 4, name: 'Full Denture', category: 'denture', description: 'Complete acrylic denture, premium teeth', basePrice: 4500, status: 'active' },
  { id: 5, name: 'Implant Crown', category: 'implant', description: 'Screw-retained implant crown', basePrice: 4200, status: 'active' },
  { id: 6, name: 'Night Guard', category: 'splint', description: 'Soft EVA night guard for bruxism', basePrice: 1200, status: 'active' },
  { id: 7, name: 'Orthodontic Retainer', category: 'orthodontic', description: 'Hawley retainer with Adams clasp', basePrice: 800, status: 'active' },
  { id: 8, name: 'Temporary Crown', category: 'crown', description: 'PMMA provisional crown', basePrice: 350, status: 'active' },
];

export const materials: Material[] = [
  { id: 1, name: 'Zirconia Block A2', type: 'Zirconia', supplier: 'Dentsply Sirona', unitPrice: 450, stockQuantity: 45, minStock: 10, status: 'in_stock' },
  { id: 2, name: 'Zirconia Block A3', type: 'Zirconia', supplier: 'Dentsply Sirona', unitPrice: 450, stockQuantity: 32, minStock: 10, status: 'in_stock' },
  { id: 3, name: 'IPS E-max Press Ingots', type: 'Press Ceramic', supplier: 'Ivoclar Vivadent', unitPrice: 380, stockQuantity: 8, minStock: 15, status: 'low_stock' },
  { id: 4, name: 'PMMA Block Clear', type: 'PMMA', supplier: 'VITA', unitPrice: 120, stockQuantity: 60, minStock: 20, status: 'in_stock' },
  { id: 5, name: 'Wieland Zenostar', type: 'Zirconia', supplier: 'Wieland', unitPrice: 520, stockQuantity: 18, minStock: 10, status: 'in_stock' },
  { id: 6, name: 'Acrylic Powder Pink', type: 'Acrylic', supplier: 'Vertex', unitPrice: 85, stockQuantity: 5, minStock: 10, status: 'low_stock' },
  { id: 7, name: 'Stainless Steel Wire 0.9mm', type: 'Orthodontic Wire', supplier: 'Ormco', unitPrice: 150, stockQuantity: 0, minStock: 5, status: 'out_of_stock' },
  { id: 8, name: 'Titanium Abutment', type: 'Implant', supplier: 'Straumann', unitPrice: 1800, stockQuantity: 12, minStock: 5, status: 'in_stock' },
];

export const invoices: Invoice[] = [
  { id: 1, invoiceNumber: 'INV-2026-001', clinicId: 1, clinicName: 'Smile Care Center', date: '2026-05-15', dueDate: '2026-06-15', subtotal: 15600, tax: 780, discount: 0, total: 16380, paid: 16380, balance: 0, status: 'paid',
    items: [{ id: 1, caseNumber: 'C-2026-001', description: 'Zirconia Crown x2', quantity: 2, unitPrice: 2800, total: 5600 }, { id: 2, caseNumber: 'C-2026-004', description: 'PFM Bridge x1', quantity: 1, unitPrice: 2200, total: 2200 }, { id: 3, caseNumber: 'C-2026-005', description: 'E-max Veneer x2', quantity: 2, unitPrice: 3500, total: 7000 }],
  },
  { id: 2, invoiceNumber: 'INV-2026-002', clinicId: 2, clinicName: 'Dental Excellence', date: '2026-05-20', dueDate: '2026-06-20', subtotal: 23400, tax: 1170, discount: 500, total: 24070, paid: 12000, balance: 12070, status: 'partial',
    items: [{ id: 4, caseNumber: 'C-2026-002', description: 'Full Denture x1', quantity: 1, unitPrice: 4500, total: 4500 }, { id: 5, caseNumber: 'C-2026-003', description: 'Implant Crown x3', quantity: 3, unitPrice: 4200, total: 12600 }, { id: 6, caseNumber: 'C-2026-007', description: 'Night Guard x2', quantity: 2, unitPrice: 1200, total: 2400 }],
  },
  { id: 3, invoiceNumber: 'INV-2026-003', clinicId: 3, clinicName: 'Al-Noor Dental', date: '2026-05-25', dueDate: '2026-06-25', subtotal: 8900, tax: 445, discount: 0, total: 9345, paid: 0, balance: 9345, status: 'sent',
    items: [{ id: 7, caseNumber: 'C-2026-006', description: 'Orthodontic Retainer x3', quantity: 3, unitPrice: 800, total: 2400 }, { id: 8, caseNumber: 'C-2026-008', description: 'Temporary Crown x5', quantity: 5, unitPrice: 350, total: 1750 }],
  },
  { id: 4, invoiceNumber: 'INV-2026-004', clinicId: 4, clinicName: 'City Dental Clinic', date: '2026-05-28', dueDate: '2026-06-28', subtotal: 11200, tax: 560, discount: 200, total: 11560, paid: 0, balance: 11560, status: 'draft',
    items: [{ id: 9, caseNumber: 'C-2026-009', description: 'Zirconia Crown x4', quantity: 4, unitPrice: 2800, total: 11200 }],
  },
];

export const payments: Payment[] = [
  { id: 1, invoiceId: 1, invoiceNumber: 'INV-2026-001', clinicName: 'Smile Care Center', amount: 16380, method: 'bank', date: '2026-05-18', reference: 'TRX-789456', notes: 'Full payment' },
  { id: 2, invoiceId: 2, invoiceNumber: 'INV-2026-002', clinicName: 'Dental Excellence', amount: 12000, method: 'check', date: '2026-05-22', reference: 'CHK-001234', notes: 'First installment' },
  { id: 3, invoiceId: 2, invoiceNumber: 'INV-2026-002', clinicName: 'Dental Excellence', amount: 6070, method: 'cash', date: '2026-05-25', reference: 'CSH-567', notes: 'Second installment' },
  { id: 4, invoiceId: 3, invoiceNumber: 'INV-2026-003', clinicName: 'Al-Noor Dental', amount: 5000, method: 'card', date: '2026-05-27', reference: 'CRD-998877', notes: 'Partial payment' },
];

export const technicians: Technician[] = [
  { id: 1, name: 'Khaled Ibrahim', specialty: 'Crown & Bridge', phone: '+20 100 123 4567', email: 'khaled@dentallab.com', status: 'active', activeCases: 12 },
  { id: 2, name: 'Sami Fares', specialty: 'Ceramic Work', phone: '+20 101 234 5678', email: 'sami@dentallab.com', status: 'active', activeCases: 8 },
  { id: 3, name: 'Omar Hossam', specialty: 'Digital Design', phone: '+20 102 345 6789', email: 'omar@dentallab.com', status: 'active', activeCases: 15 },
  { id: 4, name: 'Amira Nader', specialty: 'Denture & Acrylic', phone: '+20 103 456 7890', email: 'amira@dentallab.com', status: 'active', activeCases: 6 },
  { id: 5, name: 'Hassan Mokhtar', specialty: 'Quality Control', phone: '+20 104 567 8901', email: 'hassan@dentallab.com', status: 'active', activeCases: 5 },
  { id: 6, name: 'Mona Adel', specialty: 'Orthodontic', phone: '+20 105 678 9012', email: 'mona@dentallab.com', status: 'inactive', activeCases: 0 },
];

export const workStages: WorkStage[] = [
  { id: 1, name: 'Model Preparation', description: 'Pour and trim models', order: 1, color: '#3b82f6' },
  { id: 2, name: 'Wax-up', description: 'Wax pattern creation', order: 2, color: '#f59e0b' },
  { id: 3, name: 'Investing', description: 'Invest wax pattern', order: 3, color: '#8b5cf6' },
  { id: 4, name: 'Casting/Pressing', description: 'Metal casting or ceramic pressing', order: 4, color: '#ef4444' },
  { id: 5, name: 'Ceramic Build-up', description: 'Layer porcelain', order: 5, color: '#ec4899' },
  { id: 6, name: 'Staining & Glazing', description: 'Final characterization', order: 6, color: '#10b981' },
  { id: 7, name: 'Quality Check', description: 'Inspect and verify', order: 7, color: '#06b6d4' },
  { id: 8, name: 'Packaging', description: 'Pack for delivery', order: 8, color: '#6366f1' },
];

export const recentActivity = [
  { id: 1, action: 'Case C-2026-003 moved to Quality Check', user: 'Sami Fares', time: '10 min ago', type: 'case' },
  { id: 2, action: 'Invoice INV-2026-002 marked as partial', user: 'System', time: '25 min ago', type: 'invoice' },
  { id: 3, action: 'New case C-2026-009 received', user: 'Dr. Ahmed Salah', time: '1 hour ago', type: 'case' },
  { id: 4, action: 'Payment received from Dental Excellence', user: 'System', time: '2 hours ago', type: 'payment' },
  { id: 5, action: 'Material Zirconia Block A2 stock adjusted', user: 'Hassan Mokhtar', time: '3 hours ago', type: 'inventory' },
  { id: 6, action: 'New clinic Family Dental Care added', user: 'Admin', time: '5 hours ago', type: 'clinic' },
  { id: 7, action: 'Case C-2026-008 delivered', user: 'Khaled Ibrahim', time: '6 hours ago', type: 'case' },
];
