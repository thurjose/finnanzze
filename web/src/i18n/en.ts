import type { pt } from './pt'

// The type makes the build fail when a text exists in only one language
export const en: Record<keyof typeof pt, string> = {
  'common.loading': 'Loading',
  'common.retry': 'Try again',
  'auth.email': 'Email',
  'auth.password': 'Password',
  'login.title': 'Sign in',
  'login.keepSignedIn': 'Keep me signed in',
  'login.keepSignedInHint':
    'In the app installed on an iPhone, leave it on to stay signed in.',
  'login.submit': 'Sign in',
  'login.codeTitle': 'Verification code',
  'login.codeHint': 'Enter the 6-digit code from your authenticator app.',
  'login.code': 'Code',
  'login.rememberDevice': 'Do not ask for the code on this device for 30 days',
  'login.useRecoveryCode': 'Use a recovery code',
  'login.useAuthenticator': 'Use the authenticator app',
  'login.recoveryCode': 'Recovery code',
  'setup.title': 'Create your account',
  'setup.hint':
    'The setup code is in the server log. After you create the account, registration closes.',
  'setup.code': 'Setup code',
  'setup.passwordHint': 'At least 12 characters.',
  'setup.submit': 'Create account',
  'logout.submit': 'Sign out',
  'transactions.title': 'Transactions',
  'transactions.previousMonth': 'Previous month',
  'transactions.nextMonth': 'Next month',
  'transactions.empty': 'No transactions this month.',
  'transactions.noCategory': 'No category',
  'transactions.transfer': 'Transfer',
  'transactions.loadMore': 'Load more',
  'common.close': 'Close',
  'common.save': 'Save',
  'common.back': 'Back',
  'quick.title': 'New transaction',
  'quick.kind': 'Type',
  'quick.expense': 'Expense',
  'quick.income': 'Income',
  'quick.amount': 'Amount',
  'quick.category': 'Category',
  'quick.allCategories': 'See all categories',
  'quick.moreFields': 'More fields',
  'quick.description': 'Description',
  'quick.account': 'Account',
  'quick.date': 'Date',
  'quick.text': 'Write as text',
  'quick.textLabel': 'Write the transaction',
  'quick.textHint':
    'Description and amount. For income, use + on the amount: pix from Ana +35.',
  'quick.textRead': 'Fill in',
  'quick.noAccount':
    'You need an account to add a transaction. The accounts page does not exist yet.',
  'error.quick_text.no_amount':
    'No amount found in the text. Example: ifood 48,90',
  'error.quick_text.no_description':
    'The description is missing. Example: ifood 48,90',
  'error.transaction.invalid_amount': 'Enter an amount greater than zero.',
  'error.unknown': 'Something went wrong. Try again.',
  'error.network':
    'The server did not answer. Check the connection and try again.',
  'error.auth.invalid_credentials': 'Wrong email or password.',
  'error.auth.locked_out':
    'Too many wrong attempts. Wait 15 minutes and try again.',
  'error.auth.invalid_code': 'Wrong or expired code.',
  'error.auth.invalid_setup_code': 'Wrong setup code.',
  'error.auth.setup_closed':
    'This instance already has an account. Sign in with it.',
  'error.auth.invalid_email': 'Enter a valid email.',
  'error.auth.invalid_password': 'The password must have 12 to 128 characters.',
  'error.request.too_many': 'Too many attempts. Wait a minute and try again.',
}
