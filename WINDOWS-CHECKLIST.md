# BudgetDesk 2.026.5 Final — Windows smoke-test checklist

Export a JSON backup before updating. Open BudgetDesk.exe and compare your existing balances, allowing for automatic entries that fell due while the app was closed. For all edits, deletions and restore tests use **Support/Test-Sandbox.cmd**. Look for **CUSTOM DATA** in the window title. The sandbox stores its own budget in `%LOCALAPPDATA%\BudgetDesk\Manual-Tests-2.26.5`. See the [release notes](RELEASE-NOTES.md) for examples and the upgrade steps.

- [ ] Existing accounts, bank order, balances, entries, plans and savings goals load correctly.
- [ ] Select a bank account with 10,000 CZK as the funding source for a new 4,000 CZK deposit. The account, deposit and combined balances should read 6,000, 4,000 and 10,000 CZK. Return part before maturity and the rest at maturity. Confirm the transfers appear once in history and leave income and expenses unchanged.
- [ ] Reopen a JSON backup and check the deposit maturity, currency, color, transfers and remaining balance.
- [ ] Daily expenses → Templates → + New: save a template with an optional amount. Use it, enter an amount and Save. Exactly one new transaction is recorded.
- [ ] Use a template and cancel its draft. The balance and transaction count stay unchanged.
- [ ] Create/use a fixed-amount split template. The purchase is deducted once and category shares remain correct.
- [ ] In a new entry, type a payee and save. On the next new entry, its name suggests the saved account/category.
- [ ] Choose an account/category yourself, then choose a known payee. Your choices stay in place. Editing an old entry also preserves its account.
- [ ] Save as template from an entry, then cancel the entry. The shortcut exists without an extra transaction.
- [ ] Search all history for an older purchase by payee or description. Check account/category/type filters, inclusive date ranges and Full amount. Reset filters shows all records again.
- [ ] Edit an older search result. The intended entry changes without a duplicate. Split-category results show only their share.
- [ ] Close and reopen the app. Templates, payees, entries, goals and plans remain saved.
- [ ] Minimize/restore and resize the dashboard and history view. Lower sections remain visible and page buttons expose all rows.

If something fails, note the step, what you entered and what happened. For launch errors, Start-BudgetDesk.cmd creates a startup report.
- [ ] In the test budget, leave a transaction unchecked. Verify each editing path and the total record count. Choose **Delete account and all linked records**. Reopen the sandbox and check that all listed records were removed, transfers reversed and payee profiles retained.

## Expense categories in 2.026.4

- [ ] Fill the payee, amount and description. Click **+** beside Expense category. Cancel and check the draft.
- [ ] Create a category with an icon and monthly budget. Verify immediate selection and the saved expense after reopening.
- [ ] With more than 20 categories, split 74 CZK into 50 and 24 on different tabs and check for one 74 CZK charge.
- [ ] Reload a copy of an earlier budget. Check for duplicate categories, ensure custom limits are preserved and confirm a deleted unused preset stays deleted after a save.

## Term deposit corrections in 2.026.3

- [ ] In the sandbox add a new deposit with the default funding source. Confirm the full amount is added to the total and regular accounts are unchanged. Edit the amount and check it after reopening.
- [ ] Select an account with too little money. Check the displayed amount and starting date. Switch back to Existing deposit balance and confirm the debit disappears.
- [ ] Correct one incoming transfer on a deposit with several transfers. Verify both balances and check that the other amounts and dates are intact.
- [ ] Cancel Delete and verify the history. Then confirm deletion of a test deposit, compare the account balances with the preview and verify its transfers are gone. Confirm unrelated deposits are intact.


## Privacy and upgrades in 2.026.5

- [ ] Exit the first-run notice in the sandbox. Confirm that no due entries are posted and the choice appears again. Repeat for all languages.
- [ ] Select Windows protection. Check the CUSTOM DATA marker through language and theme changes. Export readable JSON and restore into a separate test profile.
- [ ] Withdraw consent under Privacy. Check that the app exits, the next launch prompts again and the protected file stays protected.
- [ ] Follow the [recovery and Store test plan](UPGRADE-RECOVERY.md) with synthetic data before any Store deployment.
