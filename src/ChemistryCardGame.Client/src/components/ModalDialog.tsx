import { useEffect, useId, useRef, type ReactNode } from 'react';

interface ModalDialogProps {
  open: boolean;
  title: string;
  onClose?: () => void;
  closeDisabled?: boolean;
  children: ReactNode;
}

/**
 * Accessible native <dialog> wrapper following Modern Web Guidance (top-layer, Esc handling, overscroll contain).
 */
export function ModalDialog({ open, title, onClose, closeDisabled = false, children }: ModalDialogProps) {
  const dialogRef = useRef<HTMLDialogElement>(null);
  const titleId = useId();

  useEffect(() => {
    const dialog = dialogRef.current;
    if (!dialog) return;
    if (open && !dialog.open) {
      dialog.showModal();
    } else if (!open && dialog.open) {
      dialog.close();
    }
  }, [open]);

  return (
    <dialog
      ref={dialogRef}
      aria-labelledby={titleId}
      onCancel={(e) => {
        if (closeDisabled) {
          e.preventDefault();
          return;
        }
        onClose?.();
      }}
    >
      <div
        style={{
          display: 'flex',
          alignItems: 'center',
          justifyContent: 'space-between',
          padding: '14px 18px',
          borderBottom: '1px solid rgba(72, 200, 250, 0.35)',
          background: '#081833',
        }}
      >
        <h1 id={titleId} style={{ margin: 0, fontSize: '1.1rem', fontWeight: 800, color: '#48c8fa' }}>
          {title}
        </h1>
        {onClose && !closeDisabled && (
          <button
            type="button"
            className="btn btn-ghost"
            style={{ padding: '4px 10px' }}
            onClick={onClose}
            aria-label="Đóng hộp thoại"
          >
            ✕
          </button>
        )}
      </div>
      <div style={{ padding: '18px', maxHeight: '78vh', overflowY: 'auto' }}>{children}</div>
    </dialog>
  );
}
