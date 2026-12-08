import { z } from 'zod';

/**
 * Reusable Zod schemas for form validation.
 * These schemas match the FieldDef types used in EntityFormDialog
 * and provide consistent validation across the application.
 */

// Base field schemas
export const textField = (label: string, required = false) => {
  const schema = z.string().trim();
  return required ? schema.min(1, { message: `${label} is required` }) : schema.optional();
};

export const numberField = (label: string, required = false, min?: number, max?: number) => {
  let schema = z.coerce.number();
  if (min !== undefined) schema = schema.min(min, { message: `${label} must be at least ${min}` });
  if (max !== undefined) schema = schema.max(max, { message: `${label} must be at most ${max}` });
  return required ? schema : schema.optional().nullable();
};

export const dateField = (label: string, required = false, afterToday = false, notFuture = false) => {
  let schema = z.string().refine(
    (val) => !val || !isNaN(Date.parse(val)),
    { message: `${label} must be a valid date` }
  );
  if (afterToday) {
    schema = schema.refine(
      (val) => {
        if (!val) return true;
        const date = new Date(val);
        date.setHours(0, 0, 0, 0);
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        return date > today;
      },
      { message: `${label} must be after today` }
    );
  }
  if (notFuture) {
    schema = schema.refine(
      (val) => {
        if (!val) return true;
        const date = new Date(val);
        date.setHours(0, 0, 0, 0);
        const today = new Date();
        today.setHours(0, 0, 0, 0);
        return date <= today;
      },
      { message: `${label} cannot be in the future` }
    );
  }
  return required ? schema : schema.optional().nullable();
};

export const emailField = (label: string, required = false) => {
  const schema = z.string().email({ message: `${label} must be a valid email` });
  return required ? schema : schema.optional().nullable();
};

export const phoneField = (label: string, required = false) => {
  const schema = z.string().regex(/^[+0-9()\-\s]{6,30}$/, { message: `${label} must be a valid phone number` });
  return required ? schema : schema.optional().nullable();
};

export const selectField = (label: string, required = false) => {
  const schema = z.string();
  return required ? schema.min(1, { message: `${label} is required` }) : schema.optional().nullable();
};

export const textareaField = (label: string, required = false, maxLength?: number) => {
  let schema = z.string();
  if (maxLength) schema = schema.max(maxLength, { message: `${label} must be at most ${maxLength} characters` });
  return required ? schema.min(1, { message: `${label} is required` }) : schema.optional().nullable();
};

export const checkboxField = () => z.boolean().default(false);

// Common entity schemas
export const clinicSchema = z.object({
  name: textField('Clinic Name', true),
  contact: textField('Contact Person'),
  phone: phoneField('Phone'),
  email: emailField('Email'),
  address: textField('Address'),
  city: textField('City'),
  status: selectField('Status', true),
});

export const dentistSchema = z.object({
  name: textField('Name', true),
  specialty: textField('Specialty'),
  phone: phoneField('Phone'),
  email: emailField('Email'),
  clinicID: selectField('Clinic', true),
  status: selectField('Status', true),
});

export const patientSchema = z.object({
  name: textField('Patient Name', true),
  phone: phoneField('Phone'),
  email: emailField('Email'),
  gender: selectField('Gender'),
  age: numberField('Age', false, 0, 150),
  address: textField('Address'),
  dentistID: selectField('Dentist'),
});

export const productSchema = z.object({
  name: textField('Product Name', true),
  category: selectField('Category', true),
  description: textField('Description'),
  basePrice: numberField('Base Price', true, 0),
  status: selectField('Status', true),
});

export const materialSchema = z.object({
  name: textField('Material Name', true),
  type: selectField('Type', true),
  supplierID: selectField('Supplier', true),
  unitPrice: numberField('Unit Price', true, 0),
  stockQuantity: numberField('Stock Quantity', true, 0),
  minStock: numberField('Min Stock', true, 0),
  unit: selectField('Unit', true),
  reorderQty: numberField('Reorder Qty', false, 0),
  status: selectField('Status', true),
});

export const supplierSchema = z.object({
  name: textField('Supplier Name', true),
  contactPerson: textField('Contact Person'),
  phone: phoneField('Phone'),
  email: emailField('Email'),
  address: textField('Address'),
  status: selectField('Status', true),
});

export const technicianSchema = z.object({
  name: textField('Technician Name', true),
  specialty: textField('Specialty'),
  phone: phoneField('Phone'),
  email: emailField('Email'),
  status: selectField('Status', true),
});

export const workStageSchema = z.object({
  stageName: textField('Stage Name', true),
  estimatedDuration: numberField('Estimated Duration (minutes)', true, 1),
  description: textField('Description'),
  order: numberField('Order', true, 0),
  color: textField('Color', true),
  qcDescription: textField('QC Description'),
});

export const invoiceSchema = z.object({
  clinicID: selectField('Clinic', true),
  date: dateField('Date', true),
  dueDate: dateField('Due Date', true, true), // after today
  subtotal: numberField('Subtotal', true, 0),
  tax: numberField('Tax', false, 0),
  discount: numberField('Discount', false, 0),
  total: numberField('Total', true, 0),
  status: selectField('Status', true),
});

export const paymentSchema = z.object({
  amount: numberField('Amount', true, 0.01),
  date: dateField('Date', true),
  method: selectField('Method', true),
  reference: textField('Reference'),
  notes: textField('Notes'),
});

export const expenseSchema = z.object({
  category: selectField('Category', true),
  amount: numberField('Amount', true, 0.01),
  date: dateField('Date', true),
  reference: textField('Reference'),
  notes: textField('Notes'),
});

export const salarySchema = z.object({
  employee: selectField('Employee', true),
  year: numberField('Year', true, 2020, 2030),
  month: numberField('Month', true, 1, 12),
  basicSalary: numberField('Basic Salary', true, 0),
  allowances: numberField('Allowances', false, 0),
  deductions: numberField('Deductions', false, 0),
  netAmount: numberField('Net Amount', true, 0),
  status: selectField('Status', true),
});

export const purchaseSchema = z.object({
  supplierID: selectField('Supplier', true),
  dueDate: dateField('Due Date', true, true),
  invoiceNumber: textField('Invoice Number'),
  taxAmount: numberField('Tax Amount', false, 0),
  total: numberField('Total', true, 0),
  status: selectField('Status', true),
});

export const custodySchema = z.object({
  employee: selectField('Employee', true),
  purpose: textField('Purpose', true),
  amount: numberField('Amount', true, 0.01),
  status: selectField('Status', true),
});

export const userSchema = z.object({
  username: z.string().trim().min(3, { message: 'Username must be at least 3 characters' }),
  fullName: z.string().trim().min(1, { message: 'Full Name is required' }),
  email: z.string().email({ message: 'Email must be a valid email' }),
  role: z.string().min(1, { message: 'Role is required' }),
  password: z.string().min(8, { message: 'Password must be at least 8 characters' }),
  status: z.string().min(1, { message: 'Status is required' }),
});

export const roleSchema = z.object({
  name: textField('Role Name', true),
  status: selectField('Status', true),
  permissions: z.array(z.string()).default([]),
});

// Schema map for easy lookup
export const entitySchemas: Record<string, z.ZodSchema> = {
  clinic: clinicSchema,
  dentist: dentistSchema,
  patient: patientSchema,
  product: productSchema,
  material: materialSchema,
  supplier: supplierSchema,
  technician: technicianSchema,
  workStage: workStageSchema,
  invoice: invoiceSchema,
  payment: paymentSchema,
  expense: expenseSchema,
  salary: salarySchema,
  purchase: purchaseSchema,
  custody: custodySchema,
  user: userSchema,
  role: roleSchema,
};

/**
 * Create a schema from FieldDef array (for dynamic forms)
 */
export function createSchemaFromFields(
  fields: Array<{
    name: string;
    label: string;
    type?: string;
    required?: boolean;
    min?: number;
    max?: number;
    maxLength?: number;
    email?: boolean;
    phone?: boolean;
    dateAfterToday?: boolean;
    dateNotFuture?: boolean;
  }>
): z.ZodObject<any> {
  const shape: Record<string, z.ZodTypeAny> = {};

  for (const field of fields) {
    const { name, label, type = 'text', required = false, ...options } = field;

    switch (type) {
      case 'number':
        shape[name] = numberField(label, required, options.min, options.max);
        break;
      case 'date':
        shape[name] = dateField(label, required, options.dateAfterToday, options.dateNotFuture);
        break;
      case 'email':
        shape[name] = emailField(label, required);
        break;
      case 'phone':
        shape[name] = phoneField(label, required);
        break;
      case 'select':
        shape[name] = selectField(label, required);
        break;
      case 'textarea':
        shape[name] = textareaField(label, required, options.maxLength);
        break;
      case 'checkbox':
        shape[name] = checkboxField();
        break;
      default:
        shape[name] = textField(label, required);
    }
  }

  return z.object(shape);
}

/**
 * Validate form data against schema and return errors in FieldDef format
 */
export function validateWithSchema<T extends Record<string, unknown>>(
  schema: z.ZodSchema<T>,
  data: T
): Record<string, string> {
  const result = schema.safeParse(data);
  if (result.success) return {};

  const errors: Record<string, string> = {};
  for (const issue of result.error.issues) {
    const path = issue.path.join('.');
    if (!errors[path]) {
      errors[path] = issue.message;
    }
  }
  return errors;
}