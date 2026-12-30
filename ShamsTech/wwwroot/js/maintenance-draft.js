const MaintenanceDraft = (() => {

    const dbName = "ShamsTechMaintenance";
    const storeName = "drafts";
    const draftKey = "maintenance";

    function openDatabase() {

        return new Promise((resolve, reject) => {

            const request = indexedDB.open(dbName, 1);

            request.onupgradeneeded = function () {

                const db = request.result;

                if (!db.objectStoreNames.contains(storeName)) {
                    db.createObjectStore(storeName);
                }
            };

            request.onsuccess = function () {
                resolve(request.result);
            };

            request.onerror = function () {
                reject(request.error);
            };
        });
    }

    async function save(data) {

        const db = await openDatabase();

        return new Promise((resolve, reject) => {

            const transaction = db.transaction(
                storeName,
                "readwrite"
            );

            const store = transaction.objectStore(storeName);

            store.put(data, draftKey);

            transaction.oncomplete = function () {
                db.close();
                resolve();
            };

            transaction.onerror = function () {
                db.close();
                reject(transaction.error);
            };

            transaction.onabort = function () {
                db.close();
                reject(transaction.error);
            };
        });
    }

    async function take() {

        const db = await openDatabase();

        return new Promise((resolve, reject) => {

            const transaction = db.transaction(
                storeName,
                "readwrite"
            );

            const store = transaction.objectStore(storeName);

            const request = store.get(draftKey);

            let draft = null;

            request.onsuccess = function () {

                draft = request.result || null;

                if (draft) {
                    store.delete(draftKey);
                }
            };

            transaction.oncomplete = function () {
                db.close();
                resolve(draft);
            };

            transaction.onerror = function () {
                db.close();
                reject(transaction.error);
            };

            transaction.onabort = function () {
                db.close();
                reject(transaction.error);
            };
        });
    }

    return {
        save,
        take
    };

})();