export type WhatsAppSender = 'customer' | 'bot' | 'staff';
export type WhatsAppDirection = 'inbound' | 'outbound';
export type WhatsAppMessageStatus = 'received' | 'sent' | 'failed';

export interface WhatsAppMessage {
    id: number;
    conversationId: number;
    waMessageId: string | null;
    direction: WhatsAppDirection;
    sender: WhatsAppSender;
    body: string;
    status: WhatsAppMessageStatus;
    errorText: string | null;
    staffUserId: number | null;
    /** Unix ms */
    sentAt: number;
}

export interface WhatsAppConversation {
    id: number;
    waId: string;
    profileName: string | null;
    /** 'whatsapp' (n8n bot number) or 'web' (live chat on the public website). */
    channel: 'whatsapp' | 'web' | 'ai';
    /** Web chat: the phone number the visitor gave. */
    visitorPhone: string | null;
    /** Unix ms */
    lastMessageAt: number;
    lastInboundAt: number | null;
    lastMessagePreview: string | null;
    unreadCount: number;
    /** A staff member took over: the n8n bot is not auto-replying. */
    botPaused: boolean;
    /** Inside WhatsApp's 24-hour free-form reply window. */
    canReply: boolean;
}

export interface WhatsAppConversationList {
    success: boolean;
    data: WhatsAppConversation[];
    unreadTotal: number;
}

export interface WhatsAppMessagePage {
    success: boolean;
    data: WhatsAppMessage[];
    hasMore: boolean;
    conversation: WhatsAppConversation;
}

export interface WhatsAppSendResult {
    success: boolean;
    data?: WhatsAppMessage;
    message?: string | null;
}

export interface WhatsAppLiveMessage {
    conversation: WhatsAppConversation;
    message: WhatsAppMessage;
}
