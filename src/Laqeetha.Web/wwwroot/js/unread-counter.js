// Unread counter in the navigation bar (PG-16, US-22). _Layout includes this script for Students only.
// Exactly ONE call to EP-24 per page load, and no timers: the number is not refreshed in the background.
// The Notifications page (notifications.js) updates the badge itself with unreadCounter.set(...)
// after it loads the list or marks a notification as read, so it never needs a second EP-24 call.
const unreadCounter = (function () {
    const badge = document.getElementById("unread-count");
    const dot = document.getElementById("unread-dot");
    let setByPage = false;

    // The number next to Notifications, and the dot on the menu button of a narrow screen.
    function show(count) {
        if (badge) {
            api.setText(badge, count);
        }
        if (dot) {
            dot.hidden = count === 0;
        }
    }

    // Used by the Notifications page. After this, the (older) EP-24 answer is not shown any more.
    function set(count) {
        setByPage = true;
        show(count);
    }

    async function load() {
        const result = await api.get("/api/notifications/unread-count");
        if (result.ok && !setByPage) {
            show(result.data.unreadCount);
        }
    }

    load();

    return { set: set };
})();
