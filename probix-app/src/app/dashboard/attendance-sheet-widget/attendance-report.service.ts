import { Injectable } from '@angular/core';
import jsPDF from 'jspdf';
import autoTable from 'jspdf-autotable';
import { AttendanceRow } from './attendance-sheet-widget';

export interface ReportStats {
    total: number;
    present: number;
    late: number;
    absent: number;
    leave: number;
    onWay: number;
    onBreak: number;
    pending: number;
}

export interface WhatsAppReportConfig {
    companyName: string;
    companyLogoUrl?: string;
    mdWhatsAppNumber?: string;
    chairmanWhatsAppNumber?: string;
    additionalNumbers?: string;
    reportEnabled: boolean;
    reportTimeHour: number;
}

@Injectable({ providedIn: 'root' })
export class AttendanceReportService {
    generatePdf(rows: AttendanceRow[], stats: ReportStats, config: WhatsAppReportConfig): jsPDF {
        const doc = new jsPDF({ orientation: 'portrait', unit: 'mm', format: 'a4' });
        const pageWidth = doc.internal.pageSize.getWidth();
        const pageHeight = doc.internal.pageSize.getHeight();
        const now = new Date();
        const dateStr = now.toLocaleDateString('en-US', { weekday: 'long', year: 'numeric', month: 'long', day: 'numeric' });
        const timeStr = now.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', hour12: true });

        // ── HEADER BACKGROUND ──
        doc.setFillColor(15, 23, 42); // #0f172a dark navy
        doc.rect(0, 0, pageWidth, 42, 'F');

        // Header accent bar (gradient simulation — thin colored strip at bottom of header)
        doc.setFillColor(34, 197, 94); // green accent
        doc.rect(0, 40, pageWidth * (stats.present / Math.max(stats.total, 1)), 2, 'F');
        doc.setFillColor(245, 158, 11); // amber
        const presentW = pageWidth * (stats.present / Math.max(stats.total, 1));
        doc.rect(presentW, 40, pageWidth * (stats.late / Math.max(stats.total, 1)), 2, 'F');
        doc.setFillColor(239, 68, 68); // red
        const lateW = presentW + pageWidth * (stats.late / Math.max(stats.total, 1));
        doc.rect(lateW, 40, pageWidth * (stats.absent / Math.max(stats.total, 1)), 2, 'F');

        // Company name
        doc.setTextColor(255, 255, 255);
        doc.setFontSize(18);
        doc.setFont('helvetica', 'bold');
        doc.text(config.companyName || 'ProBix HR', 14, 16);

        // Report title
        doc.setFontSize(10);
        doc.setFont('helvetica', 'normal');
        doc.setTextColor(148, 163, 184); // slate-400
        doc.text('Daily Attendance Report', 14, 23);

        // Date on right
        doc.setFontSize(9);
        doc.setTextColor(203, 213, 225); // slate-300
        doc.text(dateStr, pageWidth - 14, 16, { align: 'right' });
        doc.text(`Generated: ${timeStr}`, pageWidth - 14, 22, { align: 'right' });

        // ── SUMMARY CARDS ──
        const cardY = 50;
        const cardH = 24;
        const cardW = (pageWidth - 28 - 15) / 5; // 5 cards
        const cards = [
            { label: 'Total', value: stats.total, color: [99, 102, 241] as [number, number, number] },
            { label: 'On Time', value: stats.present, color: [34, 197, 94] as [number, number, number] },
            { label: 'Late', value: stats.late, color: [245, 158, 11] as [number, number, number] },
            { label: 'On Leave', value: stats.leave, color: [99, 102, 241] as [number, number, number] },
            { label: 'Absent', value: stats.absent, color: [239, 68, 68] as [number, number, number] }
        ];

        cards.forEach((card, i) => {
            const x = 14 + i * (cardW + 4);
            // Card background (light)
            const [r, g, b] = card.color;
            doc.setFillColor(r + 200 > 255 ? 255 : r + 200, g + 200 > 255 ? 255 : g + 200, b + 200 > 255 ? 255 : b + 200);
            // Use a lighter shade for bg
            doc.setFillColor(248, 250, 252);
            doc.roundedRect(x, cardY, cardW, cardH, 3, 3, 'F');
            // Left accent border
            doc.setFillColor(...card.color);
            doc.rect(x, cardY, 3, cardH, 'F');
            // Value
            doc.setTextColor(...card.color);
            doc.setFontSize(20);
            doc.setFont('helvetica', 'bold');
            doc.text(String(card.value), x + cardW / 2, cardY + 13, { align: 'center' });
            // Label
            doc.setFontSize(8);
            doc.setFont('helvetica', 'normal');
            doc.setTextColor(100, 116, 139); // slate-500
            doc.text(card.label, x + cardW / 2, cardY + 20, { align: 'center' });
            // Percent
            const pct = stats.total ? Math.round((card.value / stats.total) * 100) : 0;
            if (i > 0) {
                doc.setFontSize(7);
                doc.setTextColor(...card.color);
                doc.text(`${pct}%`, x + cardW - 4, cardY + 5, { align: 'right' });
            }
        });

        // ── SECTION TITLE ──
        const tableY = cardY + cardH + 10;
        doc.setFontSize(11);
        doc.setFont('helvetica', 'bold');
        doc.setTextColor(30, 41, 59); // slate-800
        doc.text('Employee Attendance Details', 14, tableY);
        doc.setDrawColor(226, 232, 240); // slate-200
        doc.line(14, tableY + 2, pageWidth - 14, tableY + 2);

        // ── TABLE ──
        const tableRows = rows.map((row) => [
            row.name,
            row.employeeId ?? '—',
            row.designation,
            row.branch,
            row.punchInTime ? this.formatTime(row.punchInTime) : '—',
            row.punchOutTime ? this.formatTime(row.punchOutTime) : '—',
            row.status === 'present' ? 'On Time' : row.status === 'late' ? 'Late' : row.status === 'on-the-way' ? 'On Way' : row.status === 'leave' ? 'On Leave' : 'Absent'
        ]);

        autoTable(doc, {
            startY: tableY + 5,
            head: [['Employee', 'ID', 'Designation', 'Branch', 'Punch In', 'Punch Out', 'Status']],
            body: tableRows,
            theme: 'grid',
            headStyles: {
                fillColor: [15, 23, 42],
                textColor: [255, 255, 255],
                fontStyle: 'bold',
                fontSize: 8,
                cellPadding: 4
            },
            bodyStyles: {
                fontSize: 8,
                cellPadding: 3,
                textColor: [30, 41, 59]
            },
            columnStyles: {
                0: { cellWidth: 38, fontStyle: 'bold' },
                1: { cellWidth: 18 },
                2: { cellWidth: 32 },
                3: { cellWidth: 28 },
                4: { cellWidth: 20 },
                5: { cellWidth: 20 },
                6: { cellWidth: 20 }
            },
            alternateRowStyles: { fillColor: [248, 250, 252] },
            didDrawCell: (data: any) => {
                // Color the status cell
                if (data.section === 'body' && data.column.index === 6) {
                    const status = data.cell.text[0];
                    let color: [number, number, number] = [239, 68, 68];
                    let bgColor: [number, number, number] = [254, 242, 242];
                    if (status === 'On Time') {
                        color = [34, 197, 94];
                        bgColor = [240, 253, 244];
                    } else if (status === 'Late') {
                        color = [245, 158, 11];
                        bgColor = [255, 251, 235];
                    } else if (status === 'On Way') {
                        color = [99, 102, 241];
                        bgColor = [238, 242, 255];
                    } else if (status === 'On Leave') {
                        color = [79, 70, 229];
                        bgColor = [238, 242, 255];
                    }
                    doc.setFillColor(...bgColor);
                    doc.rect(data.cell.x, data.cell.y, data.cell.width, data.cell.height, 'F');
                    doc.setTextColor(...color);
                    doc.setFontSize(7);
                    doc.setFont('helvetica', 'bold');
                    doc.text(status, data.cell.x + data.cell.width / 2, data.cell.y + data.cell.height / 2 + 2, { align: 'center' });
                }
            },
            margin: { left: 14, right: 14 }
        });

        // ── FOOTER ──
        const finalY = (doc as any).lastAutoTable?.finalY ?? 200;
        const footerY = Math.max(finalY + 10, pageHeight - 18);
        doc.setFillColor(15, 23, 42);
        doc.rect(0, footerY, pageWidth, pageHeight - footerY, 'F');
        doc.setTextColor(148, 163, 184);
        doc.setFontSize(8);
        doc.setFont('helvetica', 'normal');
        doc.text(`Generated by ProBix HR System • ${dateStr} at ${timeStr}`, pageWidth / 2, footerY + 6, { align: 'center' });
        doc.text('Confidential — For Management Use Only', pageWidth / 2, footerY + 12, { align: 'center' });

        return doc;
    }

    downloadPdf(rows: AttendanceRow[], stats: ReportStats, config: WhatsAppReportConfig): void {
        const doc = this.generatePdf(rows, stats, config);
        const now = new Date();
        const filename = `Attendance_Report_${now.getFullYear()}_${String(now.getMonth() + 1).padStart(2, '0')}_${String(now.getDate()).padStart(2, '0')}.pdf`;
        doc.save(filename);
    }

    private formatTime(time: Date): string {
        return time.toLocaleTimeString('en-US', { hour: '2-digit', minute: '2-digit', hour12: true });
    }
}
