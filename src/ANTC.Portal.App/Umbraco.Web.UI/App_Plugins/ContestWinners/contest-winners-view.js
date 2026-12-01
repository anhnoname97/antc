import { UmbLitElement } from '@umbraco-cms/backoffice/lit-element';
import { html, nothing, css } from '@umbraco-cms/backoffice/external/lit';
import { UMB_AUTH_CONTEXT } from '@umbraco-cms/backoffice/auth';
import { blobDownload } from '@umbraco-cms/backoffice/utils';
import { contestStyles } from '../ContestManagement/contest-theme.js?v=1.15.13';
import { pageSizeSelect } from '../ContestManagement/contest-page-size.js?v=1.15.13';
import { DEFAULT_PAGE_SIZE } from '../ContestManagement/contest-pagination.js?v=1.15.13';

const API_BASE = '/umbraco/management/api/v1/antc/contest-winners';

const formatDateTime = value => {
    if (!value) return '—';
    try {
        return new Intl.DateTimeFormat('vi-VN', {
            dateStyle: 'short',
            timeStyle: 'medium',
            timeZone: 'Asia/Ho_Chi_Minh'
        }).format(new Date(value));
    } catch {
        return String(value);
    }
};

const formatDateOnly = value => {
    if (!value) return '—';
    try {
        return new Intl.DateTimeFormat('vi-VN', {
            dateStyle: 'long',
            timeZone: 'Asia/Ho_Chi_Minh'
        }).format(new Date(value));
    } catch {
        return String(value);
    }
};

const STATUS_MAP = {
    pending: { label: 'Chờ xử lý', class: 'badge-pending' },
    verified: { label: 'Đã xác minh', class: 'badge-verified' },
    shipping: { label: 'Đang trao giải', class: 'badge-shipping' },
    completed: { label: 'Đã hoàn tất', class: 'badge-completed' },
    cancelled: { label: 'Đã hủy', class: 'badge-cancelled' },
};

const DELIVERY_MAP = {
    bank_transfer: 'Chuyển khoản',
    postal: 'Gửi bưu điện',
    in_person: 'Trao trực tiếp',
    other: 'Hình thức khác'
};

const extraStyles = css`
    .kpi-row {
        display: grid;
        grid-template-columns: repeat(auto-fit, minmax(150px, 1fr));
        gap: 14px;
        margin-bottom: 22px;
    }
    .kpi-card {
        background: var(--cm-surface);
        border: 1px solid var(--cm-border);
        border-radius: var(--cm-radius);
        padding: 14px 18px;
        cursor: pointer;
        transition: all 0.15s ease;
        position: relative;
    }
    .kpi-card:hover {
        border-color: var(--cm-accent);
        transform: translateY(-1px);
        box-shadow: 0 4px 10px rgba(0, 0, 0, 0.05);
    }
    .kpi-card.active {
        border-color: var(--cm-accent);
        box-shadow: 0 0 0 2px var(--cm-accent);
    }
    .kpi-card .kpi-label {
        font-size: 12px;
        font-weight: 600;
        color: var(--cm-muted);
        text-transform: uppercase;
        letter-spacing: 0.5px;
        margin-bottom: 6px;
    }
    .kpi-card .kpi-value {
        font-size: 24px;
        font-weight: 700;
        line-height: 1.2;
    }
    .kpi-card.kpi-total .kpi-value { color: var(--cm-text); }
    .kpi-card.kpi-pending .kpi-value { color: #b45309; }
    .kpi-card.kpi-verified .kpi-value { color: #1d4ed8; }
    .kpi-card.kpi-shipping .kpi-value { color: #6d28d9; }
    .kpi-card.kpi-completed .kpi-value { color: #15803d; }
    .kpi-card.kpi-cancelled .kpi-value { color: #b91c1c; }

    .badge-pill {
        display: inline-flex;
        align-items: center;
        gap: 4px;
        padding: 3px 8px;
        border-radius: 9999px;
        font-size: 12px;
        font-weight: 600;
        white-space: nowrap;
    }
    .badge-pending { background: #fef3c7; color: #b45309; border: 1px solid #fde68a; }
    .badge-verified { background: #dbeafe; color: #1d4ed8; border: 1px solid #bfdbfe; }
    .badge-shipping { background: #ede9fe; color: #6d28d9; border: 1px solid #ddd6fe; }
    .badge-completed { background: #dcfce7; color: #15803d; border: 1px solid #bbf7d0; }
    .badge-cancelled { background: #fee2e2; color: #b91c1c; border: 1px solid #fecaca; }

    .winner-phone {
        font-family: monospace;
        font-weight: 600;
        font-size: 13px;
        color: var(--cm-accent-text);
    }
    .phone-cell {
        display: flex;
        align-items: center;
        gap: 6px;
    }
    .btn-msg {
        background: transparent;
        border: 1px solid #cbd5e1;
        border-radius: 4px;
        padding: 2px 6px;
        cursor: pointer;
        font-size: 11px;
        color: #475569;
        display: inline-flex;
        align-items: center;
        gap: 4px;
        transition: all 0.15s ease;
    }
    .btn-msg:hover {
        background: #f1f5f9;
        border-color: var(--cm-accent);
        color: var(--cm-accent-text);
    }
    .winner-details {
        font-size: 12px;
        color: var(--cm-muted);
        margin-top: 4px;
        line-height: 1.4;
    }
    .winner-tracking {
        display: inline-block;
        padding: 2px 6px;
        background: #f1f5f9;
        border-radius: 4px;
        font-family: monospace;
        font-size: 11px;
        color: #334155;
        border: 1px solid #cbd5e1;
        margin-top: 2px;
    }
    .btn-icon {
        display: inline-flex;
        align-items: center;
        gap: 6px;
    }
    .dialog-grid {
        display: grid;
        grid-template-columns: 1fr 1fr;
        gap: 16px;
    }
    .dialog-grid .full-span {
        grid-column: 1 / -1;
    }
    .cancel-hint {
        color: #b91c1c;
        font-size: 12px;
        margin-top: 4px;
    }

    /* BULK ACTION BAR */
    .bulk-bar {
        display: flex;
        align-items: center;
        justify-content: space-between;
        background: #eff6ff;
        border: 1px solid #bfdbfe;
        border-radius: var(--cm-radius);
        padding: 10px 16px;
        margin-bottom: 14px;
        animation: fadeIn 0.2s ease;
    }
    .bulk-bar .count-info {
        font-size: 13px;
        font-weight: 600;
        color: #1e40af;
    }
    .bulk-bar .btn-group {
        display: flex;
        gap: 8px;
    }

    .table-actions {
        display: flex;
        gap: 6px;
        justify-content: flex-end;
    }
    .btn-table-action {
        padding: 3px 8px;
        font-size: 12px;
        border-radius: 4px;
        border: 1px solid var(--cm-border);
        background: var(--cm-surface);
        cursor: pointer;
    }
    .btn-table-action:hover {
        background: var(--cm-hover);
        border-color: var(--cm-border-strong);
    }
    .btn-table-action.primary {
        background: var(--cm-accent);
        color: #fff;
        border-color: var(--cm-accent);
    }
    .btn-table-action.primary:hover {
        background: var(--cm-accent-hover);
    }

    @keyframes fadeIn {
        from { opacity: 0; transform: translateY(-4px); }
        to { opacity: 1; transform: translateY(0); }
    }
`;

export class ContestWinnersView extends UmbLitElement {
    static styles = [contestStyles, extraStyles];

    static properties = {
        _busy: { state: true },
        _exporting: { state: true },
        _error: { state: true },
        _message: { state: true },
        _options: { state: true },
        _contestId: { state: true },
        _data: { state: true },
        _search: { state: true },
        _prizeId: { state: true },
        _status: { state: true },
        _page: { state: true },
        _pageSize: { state: true },
        _editingWinner: { state: true },
        _formStatus: { state: true },
        _formDeliveryType: { state: true },
        _selectedKeys: { state: true },
        _showBulkModal: { state: true },
        _bulkStatus: { state: true },
        _bulkDeliveryType: { state: true },
    };

    constructor() {
        super();
        this._busy = true;
        this._exporting = false;
        this._error = '';
        this._message = '';
        this._options = [];
        this._contestId = '';
        this._data = null;
        this._search = '';
        this._prizeId = '';
        this._status = '';
        this._page = 1;
        this._pageSize = DEFAULT_PAGE_SIZE;
        this._editingWinner = null;
        this._formStatus = 'pending';
        this._formDeliveryType = '';
        this._selectedKeys = new Set();
        this._showBulkModal = false;
        this._bulkStatus = 'verified';
        this._bulkDeliveryType = '';

        this.consumeContext(UMB_AUTH_CONTEXT, auth => {
            if (auth && !this._auth) {
                this._auth = auth;
                this._initOptions();
            }
        });
    }

    async _request(path, options = {}, retry = true) {
        const token = await this._auth.getLatestToken();
        const headers = new Headers(options.headers);
        if (token) headers.set('Authorization', `Bearer ${token}`);
        if (options.body && !(options.body instanceof FormData)) {
            headers.set('Content-Type', 'application/json');
        }
        const response = await fetch(API_BASE + path, {
            ...options,
            headers,
            credentials: 'same-origin',
            cache: 'no-store'
        });

        if (response.status === 401 && retry && (await this._auth.validateToken())) {
            return this._request(path, options, false);
        }

        if (!response.ok) {
            const body = await response.json().catch(() => null);
            throw new Error(
                response.status === 403
                    ? 'Bạn cần thuộc nhóm “Quản trị cuộc thi” để xem và quản trị danh sách trao thưởng.'
                    : [body?.error?.message || 'Có lỗi xảy ra khi xử lý yêu cầu.', ...Object.values(body?.error?.fields || {})].join(' ')
            );
        }
        return response;
    }

    async _initOptions() {
        this._busy = true;
        this._error = '';
        try {
            const res = await this._request('/options');
            this._options = await res.json();
            if (this._options.length > 0 && !this._contestId) {
                this._contestId = String(this._options[0].id);
                await this._loadWinners();
            }
        } catch (e) {
            this._error = e.message;
        } finally {
            this._busy = false;
        }
    }

    async _loadWinners() {
        if (!this._contestId) return;
        this._busy = true;
        this._error = '';
        try {
            const query = new URLSearchParams({
                page: String(this._page),
                pageSize: String(this._pageSize),
            });
            if (this._search.trim()) query.set('search', this._search.trim());
            if (this._prizeId) query.set('prizeId', this._prizeId);
            if (this._status) query.set('status', this._status);

            const res = await this._request(`/by-contest/${this._contestId}?${query.toString()}`);
            this._data = await res.json();
        } catch (e) {
            this._error = e.message;
            this._data = null;
        } finally {
            this._busy = false;
        }
    }

    async _onContestChange(event) {
        this._contestId = event.target.value;
        this._prizeId = '';
        this._status = '';
        this._search = '';
        this._page = 1;
        this._selectedKeys = new Set();
        await this._loadWinners();
    }

    _onFilterSubmit(event) {
        event.preventDefault();
        const form = new FormData(event.currentTarget);
        this._search = form.get('search')?.toString() || '';
        this._prizeId = form.get('prizeId')?.toString() || '';
        this._status = form.get('status')?.toString() || '';
        this._page = 1;
        this._selectedKeys = new Set();
        this._loadWinners();
    }

    _setKpiFilter(status) {
        this._status = this._status === status ? '' : status;
        this._page = 1;
        this._selectedKeys = new Set();
        this._loadWinners();
    }

    // CHECKBOX SELECTION
    _toggleSelectAll(items) {
        const eligibleItems = items.filter(i => !i.cancelled);
        const allSelected = eligibleItems.length > 0 && eligibleItems.every(i => this._selectedKeys.has(`${i.drawId}_${i.rank}`));

        const next = new Set(this._selectedKeys);
        if (allSelected) {
            eligibleItems.forEach(i => next.delete(`${i.drawId}_${i.rank}`));
        } else {
            eligibleItems.forEach(i => next.add(`${i.drawId}_${i.rank}`));
        }
        this._selectedKeys = next;
    }

    _toggleSelectOne(item) {
        const key = `${item.drawId}_${item.rank}`;
        const next = new Set(this._selectedKeys);
        if (next.has(key)) {
            next.delete(key);
        } else {
            next.add(key);
        }
        this._selectedKeys = next;
    }

    _clearSelection() {
        this._selectedKeys = new Set();
    }

    _openBulkModal() {
        if (this._selectedKeys.size === 0) return;
        this._showBulkModal = true;
        this._bulkStatus = 'verified';
        this._bulkDeliveryType = '';
        this.updateComplete.then(() => {
            this.renderRoot.querySelector('dialog#bulk-dialog')?.showModal();
        });
    }

    _closeBulkModal() {
        this.renderRoot.querySelector('dialog#bulk-dialog')?.close();
        this._showBulkModal = false;
    }

    async _saveBulkFulfillment(event) {
        event.preventDefault();
        if (this._busy || this._selectedKeys.size === 0) return;

        const form = new FormData(event.currentTarget);
        const targets = Array.from(this._selectedKeys).map(k => {
            const [drawId, rank] = k.split('_').map(Number);
            return { drawId, rank };
        });

        const body = {
            targets,
            status: form.get('status')?.toString() || 'verified',
            deliveryType: form.get('deliveryType')?.toString() || null,
            notes: form.get('notes')?.toString() || null,
        };

        this._busy = true;
        this._error = '';
        try {
            const res = await this._request(`/by-contest/${this._contestId}/bulk-fulfillment`, {
                method: 'PUT',
                body: JSON.stringify(body)
            });
            const result = await res.json();
            this._closeBulkModal();
            this._clearSelection();
            this._message = `Đã cập nhật hàng loạt thành công cho ${result.updatedCount} thí sinh.`;
            await this._loadWinners();
        } catch (e) {
            this._error = e.message;
        } finally {
            this._busy = false;
        }
    }

    async _exportCsv() {
        if (!this._contestId || this._exporting) return;
        this._exporting = true;
        this._error = '';
        try {
            const query = new URLSearchParams();
            if (this._prizeId) query.set('prizeId', this._prizeId);
            if (this._status) query.set('status', this._status);

            const res = await this._request(`/by-contest/${this._contestId}/export?${query.toString()}`);
            const blob = await res.blob();
            const contestName = this._data?.contestName || `contest-${this._contestId}`;
            const safeName = contestName.toLowerCase().replace(/[^a-z0-9]+/g, '-').replace(/^-|-$/g, '');
            blobDownload(blob, `trao-thuong-${safeName}.csv`);
            this._message = 'Đã xuất file CSV danh sách người trúng thưởng thành công.';
        } catch (e) {
            this._error = e.message;
        } finally {
            this._exporting = false;
        }
    }

    // SAO CHÉP MẪU TIN NHẮN THÔNG BÁO CHO THÍ SINH
    async _copyNotification(item) {
        const contestName = this._data?.contestName || 'Cuộc thi An toàn tài chính';
        const prizeName = item.prizeName || item.prizeCode || 'Giải thưởng';
        const msg = `[ANTC] Chúc mừng bạn ${item.fullName} (Mã số: ${item.code}) đã trúng ${prizeName} tại "${contestName}"! Ban Tổ chức xin thông báo để bạn chuẩn bị thông tin nhận thưởng. Vui lòng phản hồi tin nhắn này hoặc liên hệ hotline BTC để hoàn tất thủ tục trao giải. Trân trọng!`;

        try {
            await navigator.clipboard.writeText(msg);
            this._message = `Đã sao chép mẫu tin nhắn cho thí sinh ${item.fullName} (${item.code}). Bạn có thể dán vào SMS/Zalo để gửi ngay!`;
        } catch {
            prompt('Sao chép nội dung tin nhắn gửi thí sinh:', msg);
        }
    }

    // IN BIÊN BẢN BÀN GIAO TRAO THƯỞNG CÁ NHÂN
    _printSlip(item) {
        const contestName = this._data?.contestName || 'CUỘC THI AN TOÀN TÀI CHÍNH';
        const deliveryText = item.deliveryType ? (DELIVERY_MAP[item.deliveryType] || item.deliveryType) : 'Chưa xác định';
        const nowFormatted = formatDateOnly(new Date());

        const htmlContent = `
<!DOCTYPE html>
<html lang="vi">
<head>
    <meta charset="UTF-8">
    <title>Biên bản trao thưởng - ${item.fullName} (${item.code})</title>
    <style>
        @page { size: A4 portrait; margin: 20mm; }
        body { font-family: 'Times New Roman', Times, serif; font-size: 14pt; line-height: 1.5; color: #000; margin: 0; padding: 0; }
        .header { display: flex; justify-content: space-between; text-align: center; margin-bottom: 25px; }
        .header-left { width: 45%; }
        .header-right { width: 50%; }
        .header-left h3, .header-right h3 { margin: 0; font-size: 12pt; font-weight: bold; }
        .header-left p, .header-right p { margin: 4px 0 0; font-size: 11pt; }
        .line { border-bottom: 1px solid #000; width: 120px; margin: 6px auto 0; }
        .title { text-align: center; margin: 30px 0 20px; }
        .title h1 { font-size: 16pt; margin: 0; text-transform: uppercase; font-weight: bold; }
        .title p { margin: 5px 0 0; font-style: italic; font-size: 12pt; }
        .info-table { width: 100%; border-collapse: collapse; margin: 20px 0; }
        .info-table td { padding: 8px 12px; border: 1px solid #333; }
        .info-table td.label { font-weight: bold; width: 30%; background: #f9f9f9; }
        .commit { margin: 20px 0; text-align: justify; font-size: 13pt; text-indent: 25px; }
        .signatures { display: flex; justify-content: space-between; margin-top: 40px; text-align: center; }
        .sign-col { width: 45%; }
        .sign-col .role { font-weight: bold; text-transform: uppercase; font-size: 13pt; margin-bottom: 4px; }
        .sign-col .note { font-style: italic; font-size: 11pt; margin-bottom: 70px; }
        .sign-col .name { font-weight: bold; font-size: 13pt; }
        @media print { .no-print { display: none; } }
    </style>
</head>
<body>
    <div class="header">
        <div class="header-left">
            <h3>BAN TỔ CHỨC CUỘC THI</h3>
            <p>${contestName}</p>
            <div class="line"></div>
        </div>
        <div class="header-right">
            <h3>CỘNG HÒA XÃ HỘI CHỦ NGHĨA VIỆT NAM</h3>
            <p><strong>Độc lập - Tự do - Hạnh phúc</strong></p>
            <div class="line"></div>
        </div>
    </div>

    <div class="title">
        <h1>BIÊN BẢN BÀN GIAO & TRAO GIẢI THƯỞNG</h1>
        <p>Hôm nay, ngày ...... tháng ...... năm .........., tại Ban Tổ chức Cuộc thi tiến hành lập biên bản trao giải thưởng cho thí sinh:</p>
    </div>

    <table class="info-table">
        <tr>
            <td class="label">Họ và tên thí sinh:</td>
            <td><strong>${item.fullName}</strong></td>
        </tr>
        <tr>
            <td class="label">Mã số dự thi:</td>
            <td><strong>${item.code}</strong> (Điểm thi: ${item.score} điểm)</td>
        </tr>
        <tr>
            <td class="label">Số điện thoại liên hệ:</td>
            <td>${item.phone || '—'}</td>
        </tr>
        <tr>
            <td class="label">Giải thưởng đạt được:</td>
            <td><strong>${item.prizeName || item.prizeCode} (Hạng #${item.rank})</strong></td>
        </tr>
        <tr>
            <td class="label">Hình thức trao giải:</td>
            <td>${deliveryText}</td>
        </tr>
        <tr>
            <td class="label">Mã vận đơn / Chuyển khoản:</td>
            <td>${item.trackingCode || '—'}</td>
        </tr>
        <tr>
            <td class="label">Địa chỉ / Số tài khoản nhận:</td>
            <td>${item.recipientAddress || item.bankAccountInfo || '—'}</td>
        </tr>
        <tr>
            <td class="label">Ghi chú trao thưởng:</td>
            <td>${item.fulfillmentNotes || 'Đầy đủ hồ sơ hợp lệ theo thể lệ cuộc thi.'}</td>
        </tr>
    </table>

    <div class="commit">
        Thí sinh nhận giải cam kết mọi thông tin cung cấp nêu trên là hoàn toàn chính xác, đúng sự thật và tự chịu trách nhiệm về các nghĩa vụ tài chính/thuế phát sinh (nếu có) theo quy định của pháp luật Việt Nam. Biên bản này được lập thành 02 bản có giá trị pháp lý như nhau, mỗi bên giữ 01 bản.
    </div>

    <div class="signatures">
        <div class="sign-col">
            <div class="role">ĐẠI DIỆN BAN TỔ CHỨC</div>
            <div class="note">(Ký, ghi rõ họ tên và đóng dấu)</div>
            <div class="name">${item.fulfilledBy || 'Ban Tổ Chức'}</div>
        </div>
        <div class="sign-col">
            <div class="role">NGƯỜI NHẬN GIẢI THƯỞNG</div>
            <div class="note">(Ký và ghi rõ họ tên)</div>
            <div class="name">${item.fullName}</div>
        </div>
    </div>

    <script>
        window.addEventListener('load', () => { window.print(); });
    </script>
</body>
</html>
        `;

        const printWin = window.open('', '_blank', 'width=850,height=950');
        if (printWin) {
            printWin.document.open();
            printWin.document.write(htmlContent);
            printWin.document.close();
        }
    }

    // IN DANH SÁCH TỔNG HỢP KÝ NHẬN GIẢI THƯỞNG (ROLL SHEET)
    _printRoll() {
        const contestName = this._data?.contestName || 'CUỘC THI AN TOÀN TÀI CHÍNH';
        const items = this._data?.items?.items || [];
        const nowFormatted = formatDateTime(new Date());

        const rowsHtml = items.map((it, idx) => `
            <tr>
                <td style="text-align: center;">${idx + 1}</td>
                <td style="text-align: center; font-weight: bold;">#${it.rank}</td>
                <td><strong>${it.prizeName || it.prizeCode}</strong></td>
                <td><strong>${it.fullName}</strong></td>
                <td style="text-align: center; font-family: monospace;">${it.code}</td>
                <td style="text-align: center; font-family: monospace;">${it.phone}</td>
                <td style="text-align: center;">${it.score}</td>
                <td>${it.deliveryType ? (DELIVERY_MAP[it.deliveryType] || it.deliveryType) : '—'}</td>
                <td style="width: 130px; height: 45px;"></td>
            </tr>
        `).join('');

        const htmlContent = `
<!DOCTYPE html>
<html lang="vi">
<head>
    <meta charset="UTF-8">
    <title>Danh sách ký nhận giải thưởng - ${contestName}</title>
    <style>
        @page { size: A4 landscape; margin: 15mm; }
        body { font-family: 'Times New Roman', Times, serif; font-size: 11pt; line-height: 1.4; color: #000; margin: 0; padding: 0; }
        .header { text-align: center; margin-bottom: 20px; }
        .header h1 { font-size: 16pt; margin: 0; text-transform: uppercase; font-weight: bold; }
        .header h2 { font-size: 13pt; margin: 4px 0; font-weight: normal; }
        .header p { margin: 4px 0 0; font-size: 10pt; font-style: italic; color: #444; }
        table { width: 100%; border-collapse: collapse; margin-top: 15px; }
        th, td { border: 1px solid #333; padding: 6px 8px; font-size: 10pt; }
        th { background: #f0f0f0; font-weight: bold; text-align: center; }
        .footer { display: flex; justify-content: space-between; margin-top: 40px; text-align: center; }
        .footer-col { width: 30%; }
        .footer-col .role { font-weight: bold; text-transform: uppercase; margin-bottom: 4px; }
        .footer-col .note { font-style: italic; font-size: 9pt; margin-bottom: 60px; }
        @media print { .no-print { display: none; } }
    </style>
</head>
<body>
    <div class="header">
        <h1>DANH SÁCH THÍ SINH KÝ NHẬN GIẢI THƯỞNG</h1>
        <h2>${contestName}</h2>
        <p>Thời điểm lập danh sách: ${nowFormatted} · Tổng số thí sinh: ${items.length} người</p>
    </div>

    <table>
        <thead>
            <tr>
                <th style="width: 35px;">STT</th>
                <th style="width: 45px;">Hạng</th>
                <th>Giải thưởng</th>
                <th>Họ và tên thí sinh</th>
                <th>Mã dự thi</th>
                <th>Số điện thoại</th>
                <th style="width: 50px;">Điểm</th>
                <th>Hình thức nhận</th>
                <th style="width: 140px;">Ký nhận & Ghi họ tên</th>
            </tr>
        </thead>
        <tbody>
            ${rowsHtml}
        </tbody>
    </table>

    <div class="footer">
        <div class="footer-col">
            <div class="role">NGƯỜI LẬP DANH SÁCH</div>
            <div class="note">(Ký và ghi rõ họ tên)</div>
        </div>
        <div class="footer-col">
            <div class="role">KẾ TOÁN / HẬU CẦN</div>
            <div class="note">(Ký và ghi rõ họ tên)</div>
        </div>
        <div class="footer-col">
            <div class="role">TRƯỞNG BAN TỔ CHỨC</div>
            <div class="note">(Ký, ghi rõ họ tên và đóng dấu)</div>
        </div>
    </div>

    <script>
        window.addEventListener('load', () => { window.print(); });
    </script>
</body>
</html>
        `;

        const printWin = window.open('', '_blank', 'width=1100,height=850');
        if (printWin) {
            printWin.document.open();
            printWin.document.write(htmlContent);
            printWin.document.close();
        }
    }

    _openEditModal(winner) {
        if (winner.cancelled) return;
        this._editingWinner = winner;
        this._formStatus = winner.fulfillmentStatus || 'pending';
        this._formDeliveryType = winner.deliveryType || 'bank_transfer';
        this._error = '';
        this._message = '';
        this.updateComplete.then(() => {
            this.renderRoot.querySelector('dialog#fulfillment-dialog')?.showModal();
        });
    }

    _closeEditModal() {
        this.renderRoot.querySelector('dialog#fulfillment-dialog')?.close();
        this._editingWinner = null;
    }

    async _saveFulfillment(event) {
        event.preventDefault();
        if (this._busy || !this._editingWinner) return;

        const form = new FormData(event.currentTarget);
        const w = this._editingWinner;

        const body = {
            status: form.get('status')?.toString() || 'pending',
            deliveryType: form.get('deliveryType')?.toString() || null,
            trackingCode: form.get('trackingCode')?.toString() || null,
            recipientAddress: form.get('recipientAddress')?.toString() || null,
            bankAccountInfo: form.get('bankAccountInfo')?.toString() || null,
            notes: form.get('notes')?.toString() || null,
        };

        this._busy = true;
        this._error = '';
        try {
            await this._request(
                `/by-contest/${this._contestId}/${w.drawId}/${w.rank}/fulfillment`,
                {
                    method: 'PUT',
                    body: JSON.stringify(body)
                }
            );
            this._closeEditModal();
            this._message = `Đã cập nhật tiến độ trao thưởng cho thí sinh ${w.fullName} (${w.code}).`;
            await this._loadWinners();
        } catch (e) {
            this._error = e.message;
        } finally {
            this._busy = false;
        }
    }

    render() {
        const d = this._data;
        const kpi = d?.kpi;
        const items = d?.items?.items || [];
        const prizes = d?.prizes || [];
        const w = this._editingWinner;

        const eligibleItems = items.filter(i => !i.cancelled);
        const allSelected = eligibleItems.length > 0 && eligibleItems.every(i => this._selectedKeys.has(`${i.drawId}_${i.rank}`));
        const someSelected = eligibleItems.some(i => this._selectedKeys.has(`${i.drawId}_${i.rank}`)) && !allSelected;

        return html`
            <umb-body-layout main-no-padding>
                <div class="page">
                    <header class="page-heading">
                        <div>
                            <div class="eyebrow">Hậu kiểm & Trao giải</div>
                            <h1>Danh sách trúng thưởng theo cuộc thi</h1>
                            <p class="page-description">
                                Quản lý trạng thái liên hệ, phương thức nhận giải (chuyển khoản, bưu điện, trao trực tiếp),
                                mã vận đơn và tiến độ trao thưởng cho các thí sinh trúng giải.
                            </p>
                        </div>
                        <div style="display: flex; gap: 10px; align-items: center; flex-wrap: wrap;">
                            <button
                                class="btn-icon"
                                ?disabled=${this._busy || !items.length}
                                @click=${this._printRoll}
                                title="In danh sách ký nhận giải thưởng để phục vụ sự kiện hoặc lưu trữ"
                            >
                                <umb-icon name="icon-print"></umb-icon>
                                In danh sách ký nhận
                            </button>
                            <button
                                class="btn-icon primary"
                                ?disabled=${this._busy || this._exporting || !items.length}
                                @click=${this._exportCsv}
                            >
                                <umb-icon name="icon-download"></umb-icon>
                                ${this._exporting ? 'Đang xuất CSV…' : 'Xuất danh sách (CSV)'}
                            </button>
                        </div>
                    </header>

                    ${this._error ? html`<p class="error" role="alert">${this._error}</p>` : nothing}
                    ${this._message ? html`<p class="success-notice" role="status">${this._message}</p>` : nothing}

                    <!-- CHỌN CUỘC THI & BỘ LỌC -->
                    <div class="box filter-panel">
                        <form class="filters" @submit=${this._onFilterSubmit}>
                            <label style="display: flex; flex-direction: column; gap: 4px; min-width: 250px;">
                                <strong style="font-size: 12px; color: var(--cm-muted);">Chọn cuộc thi:</strong>
                                <select
                                    aria-label="Chọn cuộc thi"
                                    .value=${this._contestId}
                                    @change=${this._onContestChange}
                                    ?disabled=${this._busy}
                                >
                                    ${this._options.map(
                                        c => html`<option value="${c.id}" ?selected=${String(c.id) === this._contestId}>${c.name}</option>`
                                    )}
                                </select>
                            </label>

                            <label style="display: flex; flex-direction: column; gap: 4px; min-width: 180px;">
                                <strong style="font-size: 12px; color: var(--cm-muted);">Giải thưởng:</strong>
                                <select name="prizeId" aria-label="Lọc theo giải thưởng" ?disabled=${this._busy}>
                                    <option value="">Tất cả giải thưởng</option>
                                    ${prizes.map(
                                        p => html`<option value="${p.prizeId}" ?selected=${String(p.prizeId) === this._prizeId}>${p.name}</option>`
                                    )}
                                </select>
                            </label>

                            <label style="display: flex; flex-direction: column; gap: 4px; min-width: 160px;">
                                <strong style="font-size: 12px; color: var(--cm-muted);">Trạng thái:</strong>
                                <select name="status" aria-label="Lọc theo trạng thái" ?disabled=${this._busy}>
                                    <option value="">Tất cả trạng thái</option>
                                    <option value="pending" ?selected=${this._status === 'pending'}>Chờ xử lý</option>
                                    <option value="verified" ?selected=${this._status === 'verified'}>Đã xác minh</option>
                                    <option value="shipping" ?selected=${this._status === 'shipping'}>Đang trao giải</option>
                                    <option value="completed" ?selected=${this._status === 'completed'}>Đã hoàn tất</option>
                                    <option value="cancelled" ?selected=${this._status === 'cancelled'}>Đã hủy</option>
                                </select>
                            </label>

                            <label style="display: flex; flex-direction: column; gap: 4px; flex: 1; min-width: 200px;">
                                <strong style="font-size: 12px; color: var(--cm-muted);">Tìm kiếm:</strong>
                                <input
                                    name="search"
                                    type="text"
                                    placeholder="Tìm theo mã dự thi, họ tên, SĐT…"
                                    .value=${this._search}
                                    maxlength="100"
                                />
                            </label>

                            <div style="align-self: flex-end; padding-bottom: 2px;">
                                <button type="submit" class="primary" ?disabled=${this._busy}>Tìm kiếm</button>
                            </div>
                        </form>
                    </div>

                    <!-- THẺ KPI SUMMARY -->
                    ${kpi
                        ? html`
                              <div class="kpi-row">
                                  <div
                                      class="kpi-card kpi-total ${!this._status ? 'active' : ''}"
                                      @click=${() => this._setKpiFilter('')}
                                      title="Xem tất cả"
                                  >
                                      <div class="kpi-label">Tổng người trúng</div>
                                      <div class="kpi-value">${kpi.totalWinners}</div>
                                  </div>
                                  <div
                                      class="kpi-card kpi-pending ${this._status === 'pending' ? 'active' : ''}"
                                      @click=${() => this._setKpiFilter('pending')}
                                      title="Lọc Chờ xử lý"
                                  >
                                      <div class="kpi-label">Chờ xử lý</div>
                                      <div class="kpi-value">${kpi.pendingCount}</div>
                                  </div>
                                  <div
                                      class="kpi-card kpi-verified ${this._status === 'verified' ? 'active' : ''}"
                                      @click=${() => this._setKpiFilter('verified')}
                                      title="Lọc Đã xác minh"
                                  >
                                      <div class="kpi-label">Đã xác minh</div>
                                      <div class="kpi-value">${kpi.verifiedCount}</div>
                                  </div>
                                  <div
                                      class="kpi-card kpi-shipping ${this._status === 'shipping' ? 'active' : ''}"
                                      @click=${() => this._setKpiFilter('shipping')}
                                      title="Lọc Đang trao giải"
                                  >
                                      <div class="kpi-label">Đang trao giải</div>
                                      <div class="kpi-value">${kpi.shippingCount}</div>
                                  </div>
                                  <div
                                      class="kpi-card kpi-completed ${this._status === 'completed' ? 'active' : ''}"
                                      @click=${() => this._setKpiFilter('completed')}
                                      title="Lọc Đã hoàn tất"
                                  >
                                      <div class="kpi-label">Đã hoàn tất</div>
                                      <div class="kpi-value">${kpi.completedCount}</div>
                                  </div>
                                  <div
                                      class="kpi-card kpi-cancelled ${this._status === 'cancelled' ? 'active' : ''}"
                                      @click=${() => this._setKpiFilter('cancelled')}
                                      title="Lọc Đã hủy"
                                  >
                                      <div class="kpi-label">Đã hủy giải</div>
                                      <div class="kpi-value">${kpi.cancelledCount}</div>
                                  </div>
                              </div>
                          `
                        : nothing}

                    <!-- BULK ACTION BAR NẾU CÓ CHỌN DÒNG -->
                    ${this._selectedKeys.size > 0
                        ? html`
                              <div class="bulk-bar">
                                  <div class="count-info">
                                      ✓ Đã chọn <strong>${this._selectedKeys.size}</strong> thí sinh trúng giải
                                  </div>
                                  <div class="btn-group">
                                      <button class="primary" ?disabled=${this._busy} @click=${this._openBulkModal}>
                                          Cập nhật hàng loạt (${this._selectedKeys.size})
                                      </button>
                                      <button type="button" ?disabled=${this._busy} @click=${this._clearSelection}>
                                          Bỏ chọn
                                      </button>
                                  </div>
                              </div>
                          `
                        : nothing}

                    <!-- BẢNG DANH SÁCH NGƯỜI TRÚNG THƯỞNG -->
                    <section class="box">
                        <div class="panel-heading">
                            <h2>
                                Danh sách trúng giải (${d?.items?.totalItems || 0} kết quả)
                            </h2>
                            ${this._status
                                ? html`<span class="panel-note">Đang lọc theo: <strong>${STATUS_MAP[this._status]?.label || this._status}</strong></span>`
                                : nothing}
                        </div>

                        <div class="table-wrap">
                            <table>
                                <thead>
                                    <tr>
                                        <th style="width: 36px; text-align: center;">
                                            <input
                                                type="checkbox"
                                                aria-label="Chọn tất cả"
                                                .checked=${allSelected}
                                                .indeterminate=${someSelected}
                                                ?disabled=${eligibleItems.length === 0 || this._busy}
                                                @change=${() => this._toggleSelectAll(items)}
                                            />
                                        </th>
                                        <th style="width: 50px;">Hạng</th>
                                        <th>Giải thưởng</th>
                                        <th>Thí sinh</th>
                                        <th>Số điện thoại</th>
                                        <th>Điểm / Nộp bài</th>
                                        <th>Trạng thái trao giải</th>
                                        <th>Thông tin nhận giải</th>
                                        <th style="text-align: right; width: 180px;">Thao tác</th>
                                    </tr>
                                </thead>
                                <tbody>
                                    ${items.map(
                                        item => {
                                            const statusCfg = STATUS_MAP[item.fulfillmentStatus] || {
                                                label: item.fulfillmentStatus,
                                                class: 'badge-pending'
                                            };
                                            const deliveryText = item.deliveryType ? (DELIVERY_MAP[item.deliveryType] || item.deliveryType) : '—';
                                            const isSelected = this._selectedKeys.has(`${item.drawId}_${item.rank}`);
                                            return html`
                                                <tr style="${item.cancelled ? 'opacity: 0.7; background: #fff5f5;' : isSelected ? 'background: #f0fdf4;' : ''}">
                                                    <td style="text-align: center;">
                                                        <input
                                                            type="checkbox"
                                                            aria-label="Chọn dòng"
                                                            ?disabled=${item.cancelled || this._busy}
                                                            .checked=${isSelected}
                                                            @change=${() => this._toggleSelectOne(item)}
                                                        />
                                                    </td>
                                                    <td class="mono" style="font-weight: 700;">#${item.rank}</td>
                                                    <td>
                                                        <strong>${item.prizeName || item.prizeCode || 'Giải thưởng'}</strong>
                                                    </td>
                                                    <td>
                                                        <div><strong>${item.fullName}</strong></div>
                                                        <span class="mono muted" style="font-size: 11px;">${item.code}</span>
                                                    </td>
                                                    <td>
                                                        <div class="phone-cell">
                                                            <span class="winner-phone">${item.phone || '—'}</span>
                                                            ${item.phone
                                                                ? html`
                                                                      <button
                                                                          type="button"
                                                                          class="btn-msg"
                                                                          title="Sao chép mẫu tin nhắn thông báo trúng giải"
                                                                          @click=${() => this._copyNotification(item)}
                                                                      >
                                                                          💬 Mẫu SMS
                                                                      </button>
                                                                  `
                                                                : nothing}
                                                        </div>
                                                    </td>
                                                    <td>
                                                        <div><span class="badge on">${item.score} điểm</span></div>
                                                        <small class="muted">${formatDateTime(item.submittedAt)}</small>
                                                    </td>
                                                    <td>
                                                        <span class="badge-pill ${statusCfg.class}">
                                                            ${statusCfg.label}
                                                        </span>
                                                        ${item.cancelled
                                                            ? html`<div class="cancel-hint">Lý do: ${item.cancelReasonText || 'Đã hủy'}</div>`
                                                            : nothing}
                                                        ${item.fulfilledAt
                                                            ? html`<div class="winner-details">Hoàn tất: ${formatDateTime(item.fulfilledAt)}</div>`
                                                            : nothing}
                                                    </td>
                                                    <td>
                                                        <div><span class="muted">Hình thức:</span> <strong>${deliveryText}</strong></div>
                                                        ${item.trackingCode
                                                            ? html`<div><span class="winner-tracking">Mã VĐ: ${item.trackingCode}</span></div>`
                                                            : nothing}
                                                        ${item.bankAccountInfo
                                                            ? html`<div class="winner-details">STK: ${item.bankAccountInfo}</div>`
                                                            : nothing}
                                                        ${item.recipientAddress
                                                            ? html`<div class="winner-details">Đ/c: ${item.recipientAddress}</div>`
                                                            : nothing}
                                                        ${item.fulfillmentNotes
                                                            ? html`<div class="winner-details" style="font-style: italic;">"${item.fulfillmentNotes}"</div>`
                                                            : nothing}
                                                    </td>
                                                    <td style="text-align: right;">
                                                        ${item.cancelled
                                                            ? html`<span class="muted" style="font-size: 12px;">Đã hủy</span>`
                                                            : html`
                                                                  <div class="table-actions">
                                                                      <button
                                                                          type="button"
                                                                          class="btn-table-action"
                                                                          title="In biên bản bàn giao trao thưởng"
                                                                          ?disabled=${this._busy}
                                                                          @click=${() => this._printSlip(item)}
                                                                      >
                                                                          🖨️ In phiếu
                                                                      </button>
                                                                      <button
                                                                          type="button"
                                                                          class="btn-table-action primary"
                                                                          ?disabled=${this._busy}
                                                                          @click=${() => this._openEditModal(item)}
                                                                      >
                                                                          Cập nhật
                                                                      </button>
                                                                  </div>
                                                              `}
                                                    </td>
                                                </tr>
                                            `;
                                        }
                                    )}
                                </tbody>
                            </table>
                        </div>

                        ${!items.length
                            ? html`<p class="empty-state" style="padding: 30px; text-align: center; color: var(--cm-muted);">
                                  Không có người trúng giải nào phù hợp với bộ lọc đã chọn.
                              </p>`
                            : nothing}

                        <!-- PHÂN TRANG -->
                        <nav class="pager" aria-label="Phân trang người trúng giải">
                            ${pageSizeSelect(
                                this._pageSize,
                                size => {
                                    this._pageSize = size;
                                    this._page = 1;
                                    this._clearSelection();
                                    this._loadWinners();
                                },
                                this._busy,
                                'Số dòng người trúng'
                            )}
                            <button
                                ?disabled=${this._busy || !d?.items || d.items.page <= 1}
                                @click=${() => {
                                    this._page--;
                                    this._clearSelection();
                                    this._loadWinners();
                                }}
                            >
                                ← Trước
                            </button>
                            <span>Trang ${d?.items?.page || 1} / ${Math.max(1, d?.items?.totalPages || 0)}</span>
                            <button
                                ?disabled=${this._busy || !d?.items || d.items.page >= d.items.totalPages}
                                @click=${() => {
                                    this._page++;
                                    this._clearSelection();
                                    this._loadWinners();
                                }}
                            >
                                Sau →
                            </button>
                        </nav>
                    </section>

                    <!-- MODAL CẬP NHẬT TRAO THƯỞNG ĐƠN LẺ -->
                    ${w
                        ? html`
                              <dialog
                                  id="fulfillment-dialog"
                                  class="large"
                                  @close=${this._closeEditModal}
                                  @cancel=${e => {
                                      if (this._busy) e.preventDefault();
                                  }}
                              >
                                  <form @submit=${this._saveFulfillment}>
                                      <header>
                                          <h2>Cập nhật trao thưởng</h2>
                                          <button
                                              type="button"
                                              class="close"
                                              aria-label="Đóng"
                                              ?disabled=${this._busy}
                                              @click=${this._closeEditModal}
                                          >
                                              ×
                                          </button>
                                      </header>

                                      <div style="background: var(--cm-subtle); padding: 12px 16px; border-radius: 8px; margin-bottom: 16px; border: 1px solid var(--cm-border);">
                                          <div><strong>${w.fullName}</strong> (${w.code}) — <span class="winner-phone">${w.phone}</span></div>
                                          <div class="muted" style="font-size: 13px; margin-top: 2px;">
                                              ${w.prizeName} · Hạng #${w.rank} · Điểm thi: ${w.score}
                                          </div>
                                      </div>

                                      <div class="dialog-grid">
                                          <label>
                                              Tiến độ xử lý <span>*</span>
                                              <select
                                                  name="status"
                                                  required
                                                  .value=${this._formStatus}
                                                  @change=${e => (this._formStatus = e.target.value)}
                                              >
                                                  <option value="pending">Chờ xử lý (Mới trúng)</option>
                                                  <option value="verified">Đã xác minh thông tin</option>
                                                  <option value="shipping">Đang trao giải / Đang gửi quà</option>
                                                  <option value="completed">Đã hoàn tất (Đã nhận quà)</option>
                                              </select>
                                          </label>

                                          <label>
                                              Hình thức nhận thưởng
                                              <select
                                                  name="deliveryType"
                                                  .value=${this._formDeliveryType}
                                                  @change=${e => (this._formDeliveryType = e.target.value)}
                                              >
                                                  <option value="">Chưa chọn</option>
                                                  <option value="bank_transfer">Chuyển khoản ngân hàng</option>
                                                  <option value="postal">Gửi bưu điện / chuyển phát nhanh</option>
                                                  <option value="in_person">Trao trực tiếp</option>
                                                  <option value="other">Hình thức khác</option>
                                              </select>
                                          </label>

                                          <label class="full-span">
                                              Mã vận đơn / Mã ủy nhiệm chi (nếu có)
                                              <input
                                                  name="trackingCode"
                                                  type="text"
                                                  maxlength="100"
                                                  placeholder="VD: VNPOST-123456 hoặc FT2611239999"
                                                  .value=${w.trackingCode || ''}
                                              />
                                          </label>

                                          <label class="full-span">
                                              Thông tin số tài khoản / Ngân hàng
                                              <input
                                                  name="bankAccountInfo"
                                                  type="text"
                                                  maxlength="250"
                                                  placeholder="VD: Vietcombank 001100223344 - Nguyễn Văn A"
                                                  .value=${w.bankAccountInfo || ''}
                                              />
                                          </label>

                                          <label class="full-span">
                                              Địa chỉ nhận bưu phẩm / Nơi trao giải
                                              <input
                                                  name="recipientAddress"
                                                  type="text"
                                                  maxlength="500"
                                                  placeholder="Số nhà, đường, phường/xã, quận/huyện, tỉnh/thành phố"
                                                  .value=${w.recipientAddress || ''}
                                              />
                                          </label>

                                          <label class="full-span">
                                              Ghi chú hậu kiểm
                                              <textarea
                                                  name="notes"
                                                  rows="3"
                                                  maxlength="1000"
                                                  placeholder="Ghi chú xác minh, thời điểm liên hệ, người nhận thay hoặc biên bản trao thưởng…"
                                                  .value=${w.fulfillmentNotes || ''}
                                              ></textarea>
                                          </label>
                                      </div>

                                      ${this._error ? html`<p class="error" role="alert">${this._error}</p>` : nothing}

                                      <footer>
                                          <button
                                              type="button"
                                              ?disabled=${this._busy}
                                              @click=${this._closeEditModal}
                                          >
                                              Hủy
                                          </button>
                                          <button class="primary" ?disabled=${this._busy}>
                                              Lưu tiến độ
                                          </button>
                                      </footer>
                                  </form>
                              </dialog>
                          `
                        : nothing}

                    <!-- MODAL CẬP NHẬT HÀNG LOẠT (BULK MODAL) -->
                    <dialog
                        id="bulk-dialog"
                        class="large"
                        @close=${this._closeBulkModal}
                        @cancel=${e => {
                            if (this._busy) e.preventDefault();
                        }}
                    >
                        <form @submit=${this._saveBulkFulfillment}>
                            <header>
                                <h2>Cập nhật hàng loạt (${this._selectedKeys.size} thí sinh)</h2>
                                <button
                                    type="button"
                                    class="close"
                                    aria-label="Đóng"
                                    ?disabled=${this._busy}
                                    @click=${this._closeBulkModal}
                                >
                                    ×
                                </button>
                            </header>

                            <div style="background: #eff6ff; padding: 12px 16px; border-radius: 8px; margin-bottom: 16px; border: 1px solid #bfdbfe; color: #1e40af; font-size: 13px;">
                                Thao tác này sẽ áp dụng trạng thái và hình thức nhận thưởng mới cho <strong>${this._selectedKeys.size}</strong> thí sinh đã chọn. Các thí sinh đã bị hủy giải sẽ tự động được bỏ qua.
                            </div>

                            <div class="dialog-grid">
                                <label>
                                    Trạng thái mới <span>*</span>
                                    <select
                                        name="status"
                                        required
                                        .value=${this._bulkStatus}
                                        @change=${e => (this._bulkStatus = e.target.value)}
                                    >
                                        <option value="pending">Chờ xử lý (Mới trúng)</option>
                                        <option value="verified">Đã xác minh thông tin</option>
                                        <option value="shipping">Đang trao giải / Đang gửi quà</option>
                                        <option value="completed">Đã hoàn tất (Đã nhận quà)</option>
                                    </select>
                                </label>

                                <label>
                                    Hình thức nhận thưởng
                                    <select
                                        name="deliveryType"
                                        .value=${this._bulkDeliveryType}
                                        @change=${e => (this._bulkDeliveryType = e.target.value)}
                                    >
                                        <option value="">Giữ nguyên hình thức cũ</option>
                                        <option value="bank_transfer">Chuyển khoản ngân hàng</option>
                                        <option value="postal">Gửi bưu điện / chuyển phát nhanh</option>
                                        <option value="in_person">Trao trực tiếp</option>
                                        <option value="other">Hình thức khác</option>
                                    </select>
                                </label>

                                <label class="full-span">
                                    Ghi chú bổ sung
                                    <textarea
                                        name="notes"
                                        rows="3"
                                        maxlength="500"
                                        placeholder="VD: Cập nhật đợt trao thưởng ngày 23/11, đã gửi bưu điện theo danh sách…"
                                    ></textarea>
                                </label>
                            </div>

                            ${this._error ? html`<p class="error" role="alert">${this._error}</p>` : nothing}

                            <footer>
                                <button
                                    type="button"
                                    ?disabled=${this._busy}
                                    @click=${this._closeBulkModal}
                                >
                                    Hủy
                                </button>
                                <button class="primary" ?disabled=${this._busy}>
                                    Áp dụng cho ${this._selectedKeys.size} thí sinh
                                </button>
                            </footer>
                        </form>
                    </dialog>
                </div>
            </umb-body-layout>
        `;
    }
}

if (!customElements.get('antc-contest-winners-view')) {
    customElements.define('antc-contest-winners-view', ContestWinnersView);
}
