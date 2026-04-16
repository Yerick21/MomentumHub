window.reminders = {
    requestPermission: async function () {
        if (!('Notification' in window)) {
            return 'unsupported';
        }

        if (Notification.permission === 'granted') {
            return 'granted';
        }

        if (Notification.permission === 'denied') {
            return 'denied';
        }

        return await Notification.requestPermission();
    },
    scheduleReminder: function (title, body, delayMs) {
        if (!('Notification' in window) || Notification.permission !== 'granted') {
            return false;
        }

        setTimeout(() => {
            try {
                new Notification(title, { body: body || '' });
            } catch (err) {
                console.warn('Unable to show notification', err);
            }
        }, delayMs);

        return true;
    }
};
