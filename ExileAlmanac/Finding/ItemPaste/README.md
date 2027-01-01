# Item paste

The provider owns the only window paste listener. A screen that handles pastes outside fields registers with `usePagePaste` while mounted; registrations do not add listeners. A field keeps its paste, and an open dialog takes precedence over the page. Find can hand the copied text and its original focus target directly to the item dialog.
